import fs from 'node:fs';
import path from 'node:path';
import { verifyGitHubRelease, parseReleaseTag } from './engine/release-guard.mjs';
import { root, config, main, cli, required, publicProducts, inputPath } from './tools-common.mjs';
import { auditToolsRelease, assetBase } from './tools-release-content.mjs';

await main(() => {
  const flags = cli(process.argv.slice(2), ['version', 'offline-asset', 'game17-asset'], ['local-only']);
  const { tag } = parseReleaseTag(required(flags, 'version'));
  const assets = publicProducts.flatMap((product) => {
    const asset = flags[product === 'Offline' ? 'offline-asset' : 'game17-asset'];
    return asset ? [{ product, localPath: inputPath(asset, 'file'), name: assetBase(product, tag) + '.zip' }] : [];
  });
  if (!assets.length) throw new Error('Declare --offline-asset and/or --game17-asset.');
  for (const { product, localPath, name } of assets) {
    if (path.basename(localPath) !== name) throw new Error('Expected asset name: ' + name);
    const { files, sourceFiles } = auditToolsRelease(fs.readFileSync(localPath), product, tag);
    console.log(name + ': public manifest and byte privacy verified (' + files + ' package files; ' + sourceFiles + ' source files).');
  }
  if (flags['local-only']) {
    console.log('GitHub release verification not requested.');
    return;
  }
  const result = verifyGitHubRelease({ repoRoot: root, tag, repo: config.repository, expectedAssets: assets });
  for (const pass of result.passes) console.log('[PASS] ' + pass);
  for (const failure of result.failures) console.error('[FAIL] ' + failure);
  if (!result.ok) process.exitCode = 1;
});
