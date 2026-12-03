import fs from 'node:fs';
import path from 'node:path';
import { runPrivacyAudit, extractPrintableStrings, extractPngMetadataChunks } from './engine/privacy-core.mjs';
import { assertNoReparseInAncestors } from './engine/dist-stage.mjs';
import { runGitSync, spawnGitStreaming, batchByUtf16Budget } from './engine/runtime.mjs';
import { root, config, main, cli, lstat, runtimeIdentityPatterns } from './tools-common.mjs';

function exactPaths(candidateList, staged) {
  if (candidateList) {
    const rows = fs.readFileSync(candidateList, 'utf8').split(/\r?\n/).map((line) => line.trim()).filter(Boolean);
    if (!rows.length) throw new Error('Candidate list is empty.');
    for (const rel of rows) {
      if (path.isAbsolute(rel) || /:/.test(rel) || rel.split(/[\\/]/).some((part) =>
        !part || /^(?:\.|\.\.|dist|bin|obj|\.git)$/i.test(part)) || /\.local\.(props|psd1)$/i.test(rel)) {
        throw new Error('Candidate list contains a private or non-canonical path.');
      }
      const full = path.resolve(root, rel);
      assertNoReparseInAncestors(root, full);
      if (!lstat(full)?.isFile()) throw new Error('Candidate list contains a missing or non-file path.');
    }
    return rows;
  }
  if (!lstat(path.join(root, '.git'))) throw new Error('No Git repository here. Use --candidate-list before git init.');
  const result = runGitSync(root, ['ls-files', '-z', ...(staged ? ['--cached'] : [])]);
  if (result.exitCode !== 0) throw new Error('Could not enumerate Tools index paths.');
  return result.stdout.split('\0').filter(Boolean);
}

// Expand only block-prefix tabs. Slicing N columns then leaves the unused
// spaces of a split tab without changing tabs in the Markdown content.
function expandBlockTabs(line) {
  if (!line.includes('\t')) return line;
  const prefix = /^[ \t>]*(?:(?:[-+*]|[0-9]{1,9}[.)])[ \t]+)*/.exec(line)[0];
  let expanded = '';
  for (const ch of prefix) expanded += ch === '\t' ? ' '.repeat(4 - expanded.length % 4) : ch;
  return expanded + line.slice(prefix.length);
}

function flushParagraph(lines) {
  const prose = lines.join('\n').replace(/(?<![\\`])(`+)(?!`)[\s\S]*?(?<!`)\1(?!`)/g, 'CODE');
  lines.length = 0;
  return prose;
}

// Each item keeps its content column and parent; a blank line closes a still-empty item.
function* markdownProse(text) {
  const rootItem = { indent: 0, hasContent: true }, lines = [];
  let active = rootItem, fence = '', quoteDepth = 0;
  for (const raw of [...text.split('\n'), '']) {
    let line = expandBlockTabs(raw);
    const prefix = /^(?: {0,3}> ?)+/.exec(line)?.[0] || '';
    const depth = prefix.split('>').length - 1;
    line = line.slice(prefix.length);
    const previous = active.indent;
    const blank = !line.trim();
    if (fence && depth >= quoteDepth && (blank || line.startsWith(' '.repeat(previous)))) {
      const close = /^ {0,3}(`+|~+)[ \t]*$/.exec(line.slice(previous));
      if (depth === quoteDepth && close?.[1].startsWith(fence)) fence = '';
      continue;
    }
    fence = '';
    let frame = depth === quoteDepth ? active : rootItem;
    if (blank) {
      if (lines.length) yield flushParagraph(lines);
      active = frame.hasContent ? frame : frame.parent;
      quoteDepth = depth;
      continue;
    }
    const lead = /^ */.exec(line)[0].length;
    while (frame.indent > lead) frame = frame.parent;
    line = line.slice(frame.indent);
    let divider;
    for (;;) {
      divider = /^ {0,3}(?:(?:\*[ \t]*){3,}|(?:_[ \t]*){3,}|(?:-[ \t]*){3,})$/.test(line);
      const item = !divider && /^( {0,3}(?:[-+*]|[0-9]{1,9}[.)]))( +|$)/.exec(line);
      if (!item) break;
      // Only a nonempty bullet or an ordered start of 1 can interrupt prose.
      if (lines.length && lead >= previous &&
          (item[0].length === line.length || !/^(?:[-+*]|0*1[.)])$/.test(item[1].trimStart()))) break;
      if (lines.length) yield flushParagraph(lines); // Inline spans never cross list items.
      // Five or more spaces leave four or more columns for the first code block.
      const gap = item[2].length;
      const width = item[1].length + (gap && gap <= 4 && item[0].length < line.length ? gap : 1);
      frame.hasContent = true; // A nested list is content of its parent item.
      line = line.slice(width);
      frame = { parent: frame, indent: frame.indent + width, hasContent: false };
    }
    const marker = /^ {0,3}(`{3,}|~{3,})(.*)$/.exec(line);
    if (marker && !(marker[1][0] === '`' && marker[2].includes('`'))) fence = marker[1];
    const end = fence || divider || /^ {0,3}(?:#{1,6}(?:\s|$)|(?:=+|-+)[ \t]*$)/.test(line);
    // Missing container prefixes alone cannot end an open list paragraph.
    if (frame !== active && lines.length) {
      // A quote or HTML block can interrupt prose; inline tags and autolinks cannot.
      const blockStart = /^ {0,3}(?:>|<(?:!--|\?|![a-z]|!\[CDATA\[|(?:pre|script|style|textarea)(?=[ \t>]|$)|\/?(?:address|article|aside|base|basefont|blockquote|body|caption|center|col|colgroup|dd|details|dialog|dir|div|dl|dt|fieldset|figcaption|figure|footer|form|frame|frameset|h[1-6]|head|header|hr|html|iframe|legend|li|link|main|menu|menuitem|nav|noframes|ol|optgroup|option|p|param|search|section|summary|table|tbody|td|tfoot|th|thead|title|tr|track|ul)(?=[ \t>]|\/>|$)))/i.test(line);
      if (depth <= quoteDepth && !end && !blockStart) {
        lines.push(line);
        continue;
      }
      yield flushParagraph(lines);
    }
    active = frame;
    quoteDepth = depth;
    if (line.trim()) active.hasContent = true;
    if (!lines.length && line.startsWith('    ')) continue; // Indented code cannot interrupt a paragraph.
    if (!fence && line.trim()) lines.push(line);
    if (lines.length && end) yield flushParagraph(lines);
  }
}

// Decode destination characters once, after finding its Markdown delimiters.
// Keep NUL for the privacy gate rather than replacing it as a renderer would.
const linkEntities = {
  amp: '&', AMP: '&', lt: '<', LT: '<', gt: '>', GT: '>', quot: '"', QUOT: '"', apos: "'",
  period: '.', sol: '/', bsol: '\\', colon: ':', num: '#', quest: '?', percnt: '%', semi: ';',
  Tab: '\t', NewLine: '\n', nbsp: '\u00a0', copy: '©', COPY: '©', reg: '®', REG: '®',
  trade: '™', ndash: '–', mdash: '—', hellip: '…', ouml: 'ö', Ouml: 'Ö',
};

function decodeLinkDestination(raw) {
  return raw.replace(/\\([!-/:-@\[-`{-~])|&(?:#([0-9]{1,7})|#[xX]([0-9a-fA-F]{1,6})|([A-Za-z][A-Za-z0-9]*));/g,
    (match, escaped, decimal, hex, name) => {
      if (escaped) return escaped;
      if (name) return Object.hasOwn(linkEntities, name) ? linkEntities[name] : match;
      const value = hex ? parseInt(hex, 16) : Number(decimal);
      return value > 0x10ffff || (value >= 0xd800 && value <= 0xdfff) ? '\ufffd' : String.fromCodePoint(value);
    });
}

// A bare destination can contain balanced parentheses. Stop at its closing
// delimiter, not at a parenthesis that belongs to the path itself.
function linkDestination(tail, inline) {
  const input = tail.trimStart();
  const angle = input.startsWith('<');
  let i = angle ? 1 : 0, depth = 0;
  for (; i < input.length; i++) {
    const c = input[i];
    if (c === '\\' && /[!-/:-@\[-`{-~]/.test(input.charAt(i + 1))) { i++; continue; }
    if (angle) {
      if (c === '>') break;
      if (c === '<' || c === '\n') return;
    } else {
      if (/\s/.test(c) || (c === ')' && depth === 0)) break;
      if (c === '(') depth++;
      if (c === ')') depth--;
    }
  }
  if (depth || (angle && input[i] !== '>')) return;
  const rest = input.slice(i + (angle ? 1 : 0));
  if (inline && !/^(?:\s+(?:"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'|\((?:\\.|[^)\\])*\)))?\s*\)/.test(rest)) return;
  return decodeLinkDestination(input.slice(angle ? 1 : 0, i));
}

function publicDocRules(name, text) {
  const rules = new Set();
  text = text.replace(/\r\n?/g, '\n');
  const header = text.startsWith('---') && /^---[ \t]*\n([\s\S]*?)^---[ \t]*$/m.exec(text);
  // Strip only the first mapping key's indentation. Nested fields stay indented.
  const indent = header && header.index === 0 && /^( *)(?![ \t#\n])[^\n]+?:(?=[ \t]|$)/m.exec(header[1]);
  const fields = indent ? header[1].split('\n').filter(s => s.startsWith(indent[1])).map(s => s.slice(indent[1].length)).join('\n') : '';
  if (/^["']?document_type["']?[ \t]*:[ \t]+["']?(?:work_order|dispatch|worker_report|coordinator_summary)["']?[ \t]*(?:#.*)?$/im.test(fields) &&
      /^["']?(?:work_order_id|attempt_id|writeScope)["']?[ \t]*:([ \t]|$)/im.test(fields)) {
    rules.add('private exchange frontmatter: remove internal dispatch metadata');
  }
  for (const block of markdownProse(text)) {
    if (/(?:^|\s)file:[/]{2}/i.test(block)) rules.add('file URI: use a repository link or public URL');
    const opens = [];
    for (const token of block.matchAll(/\\[!-/:-@\[-`{-~]|<file:[/]{2}[^<>\x00-\x20]*>|\[|\]/gi)) {
      if (token[0][0] === '<') { rules.add('file URI: use a repository link or public URL'); continue; }
      if (token[0] === '[') { opens.push(token.index); continue; }
      if (token[0] !== ']' || !opens.length) continue;
      const start = opens.pop(), end = token.index + 1;
      const inline = block[end] === '(';
      if (!inline && !(block[end] === ':' && /^ {0,3}$/.test(block.slice(block.lastIndexOf('\n', start) + 1, start)))) continue;
      const target = linkDestination(block.slice(end + 1), inline);
      if (!target) continue;
      if (/^file:[/]{2}/i.test(target)) {
        rules.add('file URI: use a repository link or public URL');
        continue;
      }
      if (/^(?:[a-z][a-z0-9+.-]*:|\/|#|\?)/i.test(target)) continue;
      let local = target.split(/[?#]/, 1)[0];
      // Decode valid runs independently so a literal or malformed percent cannot hide a control byte.
      local = local.replace(/(?:%[0-9a-f]{2})+/gi, run => Buffer.from(run.replaceAll('%', ''), 'hex').toString('utf8'));
      if (/[\x00-\x1f\x7f]/.test(local)) {
        rules.add('invalid link target: remove control characters from the path');
        continue;
      }
      const resolved = path.resolve(root, path.dirname(name), local.replaceAll('\\', '/'));
      const rel = path.relative(root, resolved);
      if (rel === '..' || rel.startsWith('..' + path.sep) || path.isAbsolute(rel)) {
        rules.add('repo-escaping relative link: link inside the repository or use a public URL');
      }
    }
  }
  return rules;
}

function readWorkingDoc(name) {
  // Do not traverse a directory link, even if the index still lists regular children.
  let file = root;
  const parts = path.normalize(name).split(path.sep);
  for (const [i, part] of parts.entries()) {
    file = path.join(file, part);
    const stat = fs.lstatSync(file, { throwIfNoEntry: false });
    if (!stat || stat.isSymbolicLink() || (i === parts.length - 1 ? !stat.isFile() : !stat.isDirectory())) return;
  }
  return fs.readFileSync(file);
}

function decodeMarkdown(bytes) {
  const bom = bytes.length >= 2 && bytes.readUInt16BE(0);
  const encoding = bom === 0xfffe ? 'utf-16le' : bom === 0xfeff ? 'utf-16be' : 'utf-8';
  const text = new TextDecoder(encoding, { fatal: true }).decode(bytes);
  if (/[\x00-\x08\x0b\x0c\x0e-\x1f\x7f]/.test(text)) throw new Error('Binary Markdown');
  return text;
}

const isPublicDoc = name => /\.md$/i.test(name) && !/^dist[\\/]/i.test(name);
const regularMode = mode => mode === '100644' || mode === '100755';

function auditDoc(name, blob, revision = '') {
  if (!isPublicDoc(name)) return true;
  const label = '[FAIL] public-doc ' + (revision ? revision + ':' : '') + name + ': ';
  let text;
  try {
    const bytes = blob ? docGit(['cat-file', 'blob', blob], { encoding: null, maxBuffer: Infinity }) : readWorkingDoc(name);
    if (bytes === undefined) return true; // Deleted or no longer a regular working file.
    text = decodeMarkdown(bytes);
  } catch {
    console.error(label + 'encoding: unreadable or binary Markdown; use UTF-8 or BOM-marked UTF-16');
    return false;
  }
  const rules = publicDocRules(name, text);
  for (const rule of rules) console.error(label + rule);
  return !rules.size;
}

function docGit(args, options) {
  const result = runGitSync(root, args, options);
  if (result.exitCode !== 0) throw new Error('Cannot read public-doc input (git ' + args[0] + ', exit ' + result.exitCode + ').');
  return result.stdout;
}

function auditPublicDocs(files, staged) {
  let ok = true;
  if (staged) {
    // The index owns both mode and content; never open staged links on disk.
    for (const row of docGit(['ls-files', '--stage', '-z']).split('\0').filter(Boolean)) {
      const tab = row.indexOf('\t'), [mode, blob, stage] = row.slice(0, tab).split(' ');
      const name = row.slice(tab + 1);
      if (!isPublicDoc(name)) continue;
      if (stage !== '0') throw new Error('Resolve the unmerged public document: ' + name);
      if (regularMode(mode) && !auditDoc(name, blob)) ok = false;
    }
  } else {
    for (const name of new Set(files)) if (!auditDoc(name)) ok = false;
  }
  return ok;
}

function auditOutgoingDocs(range) {
  let ok = true;
  // A later fix does not remove an earlier blob from the outgoing payload.
  for (const rev of docGit(['rev-list', range]).trim().split(/\s+/).filter(Boolean)) {
    const raw = docGit(['diff-tree', '--root', '-m', '-r', '--no-renames', '--diff-filter=AMT',
      '--no-commit-id', '--raw', '--no-abbrev', '-z', rev]).split('\0');
    for (let i = 0; i < raw.length - 1; i += 2) {
      const [, mode, , blob] = raw[i].split(' ');
      if (regularMode(mode) && !auditDoc(raw[i + 1], blob, rev)) ok = false;
    }
  }
  return ok;
}

function auditPrePushDocs() {
  for (const ref of ['@{u}', 'refs/remotes/origin/main']) {
    const base = runGitSync(root, ['rev-parse', '--verify', '--quiet', ref + '^{commit}']);
    if (base.exitCode === 0) {
      console.log('pre-push: public-doc range ' + ref + '..HEAD');
      return auditOutgoingDocs(base.stdout.trim() + '..HEAD');
    }
    if (ref !== '@{u}' && base.exitCode !== 1) throw new Error('Cannot resolve public-doc outbound base.');
  }
  console.log('pre-push: no upstream or origin/main; checked working documents only');
  return true;
}

function inspectBinaryEmails(files, staged) {
  let hits = 0;
  for (const file of files) {
    if (!/\.(dll|png|jpg|jpeg|gif|tga|bmp|zip|pdb|ttf|otf|mp3|ogg|wav)$/i.test(file)) continue;
    let bytes;
    if (staged) {
      const src = runGitSync(root, ['show', ':' + file], { encoding: null });
      if (src.exitCode !== 0) throw new Error('Cannot read staged binary metadata.');
      bytes = src.stdout;
    } else {
      const full = path.resolve(root, file);
      if (!lstat(full)?.isFile()) continue;
      bytes = fs.readFileSync(full);
    }
    const regions = /\.png$/i.test(file) ? [extractPngMetadataChunks(bytes).text]
      : [...extractPrintableStrings(bytes), ...extractPrintableStrings(bytes.subarray(1))];
    if (regions.some((region) => [...region.matchAll(/[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}/g)]
      .some(([email]) => !/^(?:noreply@github\.com|[^@]+@(?:users\.noreply\.github\.com|example\.(?:com|net|org)))$/i.test(email)))) {
      console.log('[FAIL] vector4 Tools binary email (value withheld): ' + file);
      hits += 1;
    }
  }
  return hits;
}

await main(async () => {
  const flags = cli(process.argv.slice(2), ['candidate-list'], ['full-history', 'pre-push', 'staged']);
  const candidateList = flags['candidate-list'];
  const staged = Boolean(flags.staged);
  if (candidateList && (staged || flags['full-history'] || flags['pre-push'])) {
    throw new Error('--candidate-list is pre-Git content review only.');
  }
  if (staged && (flags['full-history'] || flags['pre-push'])) {
    throw new Error('Run staged and post-commit/history review separately.');
  }
  const files = exactPaths(candidateList, staged);
  const localDirectoryNames = /(?:^|[\\/])(?:Users?|WorkSpaces?)(?:[\\/]|$)/i;
  for (const file of files) {
    if (localDirectoryNames.test(file)) throw new Error('Tools privacy gate rejected a local directory component: ' + file);
  }

  // Candidate rows are file names rather than Git pathspec expressions.
  if (candidateList) process.env.GIT_LITERAL_PATHSPECS = '1';
  const { ok } = await runPrivacyAudit({
    repoRoot: root, policy: config.privacy, candidateList, staged,
    fullHistory: Boolean(flags['full-history']), prePush: Boolean(flags['pre-push']),
    log: (message) => { if (message !== 'PRIVACY AUDIT CLEAN') console.log(message); },
  });

  // Keep the Tools V5 contract when the account name is short or a generic
  // word that the shared core omits. No token is exposed in the report.
  const binaryEmailHits = inspectBinaryEmails(files, staged);
  let runtimeNameHits = 0;
  const hosted = process.env.GITHUB_ACTIONS === 'true' || /^true$/i.test(process.env.TF_BUILD ?? '');
  if (!hosted) {
    const tokens = runtimeIdentityPatterns(() => console.log('vector5: account lookup unavailable; checking OS profile name.'));
    for (const { name, word } of tokens) {
      const args = ['grep', ...(candidateList ? ['--no-index'] : staged ? ['--cached'] : []), '-l', '-z', '-I', '-F', '-e', name];
      const batches = candidateList ? batchByUtf16Budget([...args, '--'], files) : [[]];
      for (const batch of batches) {
        const res = await spawnGitStreaming(root, candidateList ? [...args, '--', ...batch] : args);
        if (![0, 1].includes(res.exitCode)) throw new Error('Tools runtime anonymity grep failed.');
        for (const file of res.stdout.toString('utf8').split('\0').filter(Boolean)) {
          let content;
          if (staged) {
            const read = runGitSync(root, ['show', ':' + file]);
            if (read.exitCode !== 0) throw new Error('Cannot inspect staged file bytes for Tools anonymity.');
            content = read.stdout;
          } else {
            const full = path.resolve(root, file);
            if (!lstat(full)?.isFile()) continue;
            content = fs.readFileSync(full, 'utf8');
          }
          if (word.test(content)) {
            console.log('[FAIL] vector5 Tools runtime-name hit (token withheld): ' + file);
            runtimeNameHits += 1;
          }
        }
      }
    }
  }
  const docsOk = auditPublicDocs(files, staged);
  const outgoingOk = !flags['pre-push'] || auditPrePushDocs();
  if (!ok || binaryEmailHits || runtimeNameHits || !docsOk || !outgoingOk) process.exitCode = 1;
  else console.log('PRIVACY AUDIT CLEAN');
});
