import fs from 'node:fs';
import path from 'node:path';
import { sha256Buffer } from './engine/runtime.mjs';
import { readAndValidateZipBuffer } from './engine/archive.mjs';
import { extractPrintableStrings } from './engine/privacy-core.mjs';
import { auditPublicArchiveBytes, extractPeCodeViewRsdsPaths, isPeBinary } from './engine/software-pack.mjs';
import { assemblyPrefix, companionFiles, config, profiles, regularFile, runtimeIdentityPatterns } from './tools-common.mjs';
import { sourceFormFiles } from './tools-source-form.mjs';

export const modFolder = 'FerriteLibUiKitTools';
const headlessAssembly = assemblyPrefix + '.Headless';
const sourceZip = 'source-form.zip';
const sourceList = 'source-files.txt';
const identityFile = 'identity.json';

export function publicBuildFiles(product) {
  if (product === 'Offline') {
    return [assemblyPrefix + '.dll', headlessAssembly + '.dll', headlessAssembly + '.deps.json', headlessAssembly + '.runtimeconfig.json']
      .map((name) => ({ buildPath: 'headless/' + name, relativePath: 'headless/' + name }));
  }
  if (product === 'Game17') {
    return [assemblyPrefix + '.dll', assemblyPrefix + '.Game17.dll']
      .map((name) => ({ buildPath: 'game17/' + name, relativePath: modFolder + '/1.7/Assemblies/' + name }));
  }
  throw new Error('Unknown public product.');
}

export function assetBase(product, tag) {
  return config.release.assetPrefix + '-' + product + '-' + tag;
}

export function publicPackageFiles(product) {
  return [
    ...publicBuildFiles(product).map(({ relativePath }) => relativePath),
    ...(product === 'Game17' ? [modFolder + '/About/About.xml', modFolder + '/LoadFolders.xml'] : []),
    ...companionFiles.map((name) => path.basename(name)),
    sourceZip, sourceList, identityFile,
  ];
}

export function fileReceipt(relativePath, full) {
  const data = fs.readFileSync(regularFile(full));
  return { path: relativePath, sha256: sha256Buffer(data), bytes: data.length };
}

const separator = String.fromCharCode(92);
const slash = '[' + separator.repeat(2) + '/]';
const backslash = separator.repeat(2);
const escapedAnyClass = '[' + backslash + 's' + backslash + 'S]';
const uncComponent = '[^\\s' + slash.slice(1, -1) + '"\'<>|?*:;=,+(){}\\[\\]]+';
const publicPatterns = [
  ['drive-absolute path', /(?<![A-Za-z0-9/:\\])[A-Za-z]:[\\/]/],
  ['UNC or device path', new RegExp(backslash + '{2,4}(?:' + uncComponent + slash + '{1,2}' + uncComponent + '|[?.]' + slash + ')')],
  ['POSIX home path', new RegExp('(?<![A-Za-z0-9/:])/ho' + 'me/[\\p{L}\\p{N}._-]+', 'u')],
  ['local file URI', /file:[\\/]{2,}(?!\s)/i],
  ['GitHub token', /(?:gh[pousr]_[A-Za-z0-9]{36}|github_pat_[A-Za-z0-9_]{20,})/],
  ['API key', /sk-[A-Za-z0-9_-]{20,}/],
  ['AWS key', /(?:AKIA|ASIA)[0-9A-Z]{16}/],
  ['private key block', new RegExp('-----' + 'BEGIN ([A-Z0-9]+ )*PRIVATE KEY-----')],
];

function assertCleanArchive(bytes, exact, label, nestedSource = false) {
  // Software Profile B owns the baseline PE and text scan. Explicitly audit
  // both ZIPs, because its default recursion does not assert a nested inventory.
  const core = auditPublicArchiveBytes(bytes, { expectedExactFiles: exact, nestedZipCheck: Boolean(nestedSource), label });
  if (!core.ok) throw new Error('Public archive rejected:\n' + core.violations.join('\n'));

  const entries = readAndValidateZipBuffer(bytes);
  const names = entries.map((entry) => entry.name).sort();
  if (entries.some((entry) => entry.isDirectory) || names.join('\n') !== [...exact].sort().join('\n')) {
    throw new Error('Public archive entries do not match the exact file manifest: ' + label);
  }
  const patterns = [...publicPatterns, ...runtimeIdentityPatterns(() => console.error("Public privacy: account lookup unavailable; checking OS profile name."))
    .map(({ word }) => ["local account or machine name", word])];
  for (const { name, data } of entries) {
    if (nestedSource && name === nestedSource) continue; // audited with its own exact manifest below
    const pe = isPeBinary(data);
    if (name.endsWith('.dll') !== pe) throw new Error('Unexpected PE file type: ' + name);
    let regions;
    if (pe) {
      regions = [
        ...extractPeCodeViewRsdsPaths(data),
        ...extractPrintableStrings(data),
        ...extractPrintableStrings(data.subarray(1)),
      ];
    } else {
      try {
        const encoding = data[0] === 0xff && data[1] === 0xfe ? 'utf-16le'
          : data[0] === 0xfe && data[1] === 0xff ? 'utf-16be' : 'utf-8';
        const content = new TextDecoder(encoding, { fatal: true }).decode(data);
        if (content.includes('\0')) throw new Error('Unexpected NUL');
        regions = [content];
      } catch {
        throw new Error('Expected public text, found undecodable bytes: ' + name);
      }
    }
    for (const [rule, re] of patterns) {
      // In JavaScript, this exact escaped character class is regex syntax, not a share.
      const normalize = !pe && name.endsWith('.mjs') && rule === 'UNC or device path';
      if (regions.some((region) => re.test(normalize ? region.replaceAll(escapedAnyClass, '[any-code-unit]') : region))) {
        throw new Error('Public archive privacy hit (' + rule + '): ' + name);
      }
    }
  }
  return new Map(entries.map((entry) => [entry.name, entry.data]));
}

export function auditPublicSourceForm(bytes) {
  return assertCleanArchive(bytes, sourceFormFiles(true), sourceZip);
}

export function auditToolsRelease(bytes, product, tag) {
  const base = assetBase(product, tag);
  const relativeNames = publicPackageFiles(product);
  const files = assertCleanArchive(bytes, relativeNames.map((name) => base + '/' + name), base + '.zip', base + '/' + sourceZip);
  const get = (name) => files.get(base + '/' + name);
  const source = auditPublicSourceForm(get(sourceZip));
  if (product === 'Game17') {
    for (const name of ['About/About.xml', 'LoadFolders.xml']) {
      if (!get(modFolder + '/' + name).equals(source.get(name))) throw new Error('Public mod metadata differs from corresponding source: ' + name);
    }
  }
  const expectedIndex = sourceFormFiles(true).join('\n') + '\n';
  if (get(sourceList).toString('utf8') !== expectedIndex) throw new Error('Public source-files.txt does not match the source archive.');
  for (const name of companionFiles) {
    if (!get(path.basename(name)).equals(source.get(name))) throw new Error('Public companion file differs from corresponding source: ' + name);
  }
  if (sha256Buffer(get('LICENSE')) !== config.licenseSha256) throw new Error('Public LICENSE does not match the pinned Tools text.');

  const identity = JSON.parse(get(identityFile).toString('utf8'));
  const compatibility = identity.ToolsCompatibility;
  const contractFields = ['windowShellContract', 'selectionOutlinePresentation', 'coordinateHitTest', 'ownerSamplingVersion'];
  const fieldsAre = (obj, keys) => obj && Object.keys(obj).sort().join('\n') === [...keys].sort().join('\n');
  if (!fieldsAre(identity, ['product', 'profile', 'version', 'ToolsCompatibility', 'files']) ||
      identity.product !== product || identity.version !== tag ||
      !profiles.includes(identity.profile) || compatibility?.profile !== identity.profile ||
      !fieldsAre(compatibility, ['profile', 'capability', ...contractFields]) ||
      typeof compatibility.capability !== 'string' || !compatibility.capability ||
      contractFields.some((name) => !Number.isInteger(compatibility[name])) ||
      !Array.isArray(identity.files) || identity.files.length !== relativeNames.length - 1) {
    throw new Error('Invalid public identity for ' + base);
  }
  const rows = new Map(identity.files.map((row) => [row.path, row]));
  for (const name of relativeNames.filter((file) => file !== identityFile)) {
    const data = get(name);
    const row = rows.get(name);
    const isAssembly = name.endsWith('.dll');
    const keys = ['path', 'bytes', 'sha256', ...(isAssembly ? ['mvid'] : [])];
    if (!fieldsAre(row, keys) || row.bytes !== data.length || row.sha256 !== sha256Buffer(data) ||
        (isAssembly && !/^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/i.test(row.mvid))) {
      throw new Error('Public identity does not match file bytes or assembly identity: ' + name);
    }
  }
  return { files: files.size, sourceFiles: source.size };
}
