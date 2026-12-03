import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseCliArgs, loadJson, normalizeComparePath, findPwsh7, runSync, runGitSync, toPosixRel } from './engine/runtime.mjs';
import { assertDistChildPath, assertNoReparseInAncestors, assertNoReparseInTree, ExclusiveDraft } from './engine/dist-stage.mjs';
import { readFileIdentity } from './engine/identity-bridge.mjs';
import { encodeUtcDosDateTime } from './engine/archive.mjs';

export const root = fileURLToPath(new URL('../', import.meta.url));
export const config = loadJson(path.join(root, 'scripts/repo.config.json'));
export const assemblyPrefix = 'FerriteLib.DevTools';
export const publicBuildReceipt = 'tools-public-build.json';
export const profiles = ['Current09'];
export const configurations = ['Release', 'Dev'];
export const products = ['All', 'Offline', 'Game17'];
export const publicProducts = ['Offline', 'Game17'];

export function cli(argv, values = [], switches = [], repeatable = []) {
  const { flags, positionals } = parseCliArgs(argv);
  if (positionals.length) throw new Error('Unexpected positional arguments.');
  for (const [key, value] of Object.entries(flags)) {
    if (switches.includes(key)) {
      if (value !== true) throw new Error('--' + key + ' is a switch; supply it without a value.');
    } else if (!values.includes(key) && !repeatable.includes(key)) {
      throw new Error('Unknown option --' + key);
    } else if ((Array.isArray(value) && !repeatable.includes(key)) ||
        [value].flat().some((item) => typeof item !== 'string' || !item.trim())) {
      throw new Error('--' + key + ' requires a value and cannot be repeated unless documented.');
    }
  }
  return flags;
}

export function required(flags, key) {
  if (!flags[key]) throw new Error('Required option: --' + key);
  return flags[key];
}

export function choice(flags, key, choices, fallback) {
  const value = flags[key] ?? fallback ?? required(flags, key);
  if (!choices.includes(value)) throw new Error('--' + key + ' must be ' + choices.join(' or ') + '.');
  return value;
}

export async function main(fn) {
  try {
    if (Number(process.versions.node.split('.')[0]) < 20) throw new Error('Node.js 20 or later is required.');
    await fn();
  } catch (err) {
    console.error(err.message);
    process.exitCode = Number.isInteger(err.exitCode) && err.exitCode > 0 ? err.exitCode : 1;
  }
}

export function lstat(file) {
  try { return fs.lstatSync(file); }
  catch (err) { if (err.code === 'ENOENT') return null; throw err; }
}

export function json(file) {
  return JSON.parse(fs.readFileSync(file, 'utf8').replace(/^\uFEFF/, ''));
}

export function putJson(file, value) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, JSON.stringify(value, null, 2) + '\n', { flag: 'wx' });
}

export function copy(source, destination) {
  fs.mkdirSync(path.dirname(destination), { recursive: true });
  fs.copyFileSync(source, destination, fs.constants.COPYFILE_EXCL);
}

export function regularFile(file) {
  if (!lstat(file)?.isFile()) throw new Error('Expected a regular file: ' + file);
  return file;
}

export function inputPath(file, kind) {
  const real = fs.realpathSync.native(path.resolve(file));
  const stat = fs.statSync(real);
  if (kind === 'file' ? !stat.isFile() : !stat.isDirectory()) throw new Error('Expected a ' + kind + ': ' + file);
  return real;
}

export function samePath(lhs, rhs) {
  return typeof lhs === 'string' && path.isAbsolute(lhs) && normalizeComparePath(lhs) === normalizeComparePath(rhs);
}

export function assertNewDistDirectory(requested) {
  if (process.platform !== 'win32') throw new Error('Immutable Tools outputs require Windows directory no-replace semantics.');
  // Check paths before normalizing Win32 aliases or alternate stream syntax.
  const raw = String(requested);
  const tail = raw.replace(/^[A-Za-z]:[\\/]/, '');
  if (/^[\\/]{2}|^[A-Za-z]:[^\\/]/.test(raw) || /:/.test(tail) ||
      tail.split(/[\\/]/).some((component) => /[. ]$/.test(component) && !['.', '..'].includes(component))) {
    throw new Error('Use a canonical local path under this Tools dist.');
  }
  const output = assertDistChildPath(root, requested);
  if (lstat(output)) throw new Error('Immutable target already exists (Mode 3a): ' + output);
  return output;
}


const moveDirectoryCommand = `
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSVersion.Major -lt 7 -or -not $IsWindows) { throw 'Immutable Tools directories require Windows pwsh 7.' }
function Assert-RealEntry($entry) {
    if (($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw 'Reparse point in immutable directory move.'
    }
}
$source = [IO.DirectoryInfo]::new($env:FERRITE_DEVTOOLS_MOVE_FROM)
$target = [IO.DirectoryInfo]::new($env:FERRITE_DEVTOOLS_MOVE_TO)
foreach ($start in @($source, $target.Parent)) {
    for ($current = $start; $null -ne $current; $current = $current.Parent) { Assert-RealEntry $current }
}
$dirs = [Collections.Generic.Stack[IO.DirectoryInfo]]::new()
$dirs.Push($source)
while ($dirs.Count -gt 0) {
    foreach ($item in $dirs.Pop().EnumerateFileSystemInfos()) {
        Assert-RealEntry $item
        if ($item -is [IO.DirectoryInfo]) { $dirs.Push($item) }
    }
}
[IO.Directory]::Move($source.FullName, $target.FullName)
`;

function moveFixedDirectory(pwsh, from, to) {
  // .NET's Windows Directory.Move uses the no-replace Win32 move. Node's
  // rename uses REPLACE_EXISTING, and the frozen engine removes a lock file.
  const result = runSync(pwsh, [
    '-NoProfile', '-NonInteractive', '-EncodedCommand', Buffer.from(moveDirectoryCommand, 'utf16le').toString('base64'),
  ], {
    env: { ...process.env, FERRITE_DEVTOOLS_MOVE_FROM: from, FERRITE_DEVTOOLS_MOVE_TO: to },
  });
  if (result.exitCode !== 0) throw new Error('Immutable directory move failed: ' + result.stderr.trim());
}

export function fixedDirectory(requested, purpose, fill) {
  const output = assertNewDistDirectory(requested);
  const pwsh = findPwsh7();
  const draft = new ExclusiveDraft(root, purpose, {
    allowDraftPrune: false,
    recoveryRoot: path.join(root, 'dist/recovery'),
  });
  try {
    fill(draft.dir);
    assertNoReparseInTree(draft.dir);
    assertNewDistDirectory(output);
    fs.mkdirSync(path.dirname(output), { recursive: true });
    assertNoReparseInAncestors(root, path.dirname(output));
    moveFixedDirectory(pwsh, draft.dir, output);
  } catch (err) {
    try {
      assertDistChildPath(root, path.join(root, 'dist/recovery'));
      const receipt = draft.dispose('Failed Tools ' + purpose);
      if (receipt.retained) err.message += '\nDraft retained: ' + receipt.retained.manifestPath;
    } catch (retainError) {
      err.message += '\nDraft remains at ' + draft.dir + ': ' + retainError.message;
    }
    throw err;
  }
  return output;
}

export const companionFiles = [
  'LICENSE', 'THIRD-PARTY-NOTICES.md',
  'docs/USE.md', 'docs/PROTOCOL.md', 'docs/CAPABILITIES.md', 'docs/EXPANSION-PLAN.md', 'docs/VIRTUAL-STAGE.md',
  'docs/ARCHITECTURE.md', 'docs/DEPENDENCIES.md', 'docs/decisions.md', 'docs/specification.md', 'docs/MIGRATION.md',
  'tools/DevTools.Client.psm1', 'tools/DevTools.Arguments.psm1',
];

export function sourceGitIdentity() {
  if (!lstat(path.join(root, '.git'))) return { sourceHead: null, sourceChanges: [] };
  const head = runGitSync(root, ['rev-parse', '--verify', 'HEAD']);
  const status = runGitSync(root, ['status', '--short']);
  if (status.exitCode !== 0) throw new Error('Cannot read Tools source status: ' + status.stderr.trim());
  return {
    sourceHead: head.exitCode === 0 ? head.stdout.trim() : null,
    sourceChanges: status.stdout.split(/\r?\n/).filter(Boolean),
  };
}

export function timestamp(explicit, { local = false } = {}) {
  let value = explicit;
  if (value && !/^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(?:\.\d{1,3})?(?:Z|\+00:00)$/.test(value)) {
    throw new Error('--timestamp must be an ISO 8601 UTC timestamp.');
  }
  if (!value && local) value = new Date();
  if (!value) {
    if (!lstat(path.join(root, '.git'))) throw new Error('--timestamp is required without Git.');
    const time = runGitSync(root, ['show', '-s', '--format=%cI', 'HEAD']);
    if (time.exitCode !== 0) throw new Error('Cannot read Git HEAD timestamp; supply --timestamp.');
    value = time.stdout.trim();
  }
  const date = new Date(value);
  encodeUtcDosDateTime(date);
  if (explicit && date.toISOString().slice(0, 19) !== explicit.slice(0, 19)) {
    throw new Error('--timestamp must be an actual UTC calendar date and time.');
  }
  return date;
}

export function listFiles(dir, { exclude = () => false } = {}) {
  const result = [];
  function walk(parent) {
    for (const entry of fs.readdirSync(parent, { withFileTypes: true })) {
      if (exclude(entry)) continue;
      const full = path.join(parent, entry.name);
      const stat = fs.lstatSync(full);
      if (stat.isDirectory()) walk(full);
      else if (stat.isFile()) result.push({ name: toPosixRel(dir, full), filePath: full });
      else throw new Error('Expected a regular directory or file: ' + full);
    }
  }
  walk(dir);
  return result.sort((a, b) => Buffer.compare(Buffer.from(a.name), Buffer.from(b.name)));
}

const constantsType = 'FerriteLib.DevTools.ToolsCompatibility';
const contractFields = {
  WindowShellContract: 'windowShellContract',
  SelectionOutlinePresentation: 'selectionOutlinePresentation',
  CoordinateHitTest: 'coordinateHitTest',
  OwnerSamplingVersion: 'ownerSamplingVersion',
};

export function toolsAssemblyIdentity(file, { core = false, requireContract = core } = {}) {
  const info = readFileIdentity(file, { constantsType: core ? constantsType : undefined });
  if (!info.fullName || !info.mvid || info.simpleName !== path.parse(file).name) {
    throw new Error('Unexpected assembly identity: ' + path.basename(file));
  }
  const fields = info.typeConstants?.fields;
  if (requireContract && (!info.typeConstants?.typePresent ||
      Object.keys(contractFields).some((key) => !Number.isInteger(fields[key])) ||
      !profiles.includes(fields.Profile) || typeof fields.Capability !== 'string' || !fields.Capability)) {
    throw new Error('Missing or invalid ToolsCompatibility contract in Tools Core.');
  }
  return {
    ...info,
    compatibility: Object.fromEntries(Object.entries(contractFields).map(([key, name]) => [name, fields?.[key] ?? null])),
    contract: core && info.typeConstants?.typePresent ? { profile: fields.Profile ?? null, capability: fields.Capability ?? null } : null,
  };
}

export function runtimeIdentityPatterns(onProfileFallback = () => {}) {
  let account = process.env.USERNAME?.trim();
  if (!account) {
    try { account = os.userInfo().username; }
    catch (err) {
      // A restricted Windows token can prevent account lookup. Still check
      // the private profile name reported by the OS, without printing it.
      const profile = process.platform === 'win32' ? process.env.USERPROFILE : null;
      if (!profile || !path.isAbsolute(profile) || !path.basename(profile)) throw err;
      account = path.basename(profile);
      onProfileFallback();
    }
  }
  const machine = process.env.COMPUTERNAME?.trim() || os.hostname();
  if (!account?.trim() || !machine?.trim()) throw new Error('Could not resolve runtime identity tokens.');
  return [...new Set([account, machine])].map((name) => ({
    name,
    word: new RegExp('(?<![A-Za-z0-9])' + name.replace(/[.*+?^\${}()|[\]\\]/g, '\\$&') + '(?![A-Za-z0-9])'),
  }));
}
