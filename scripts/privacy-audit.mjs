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
  if (!ok || binaryEmailHits || runtimeNameHits) process.exitCode = 1;
  else console.log('PRIVACY AUDIT CLEAN');
});
