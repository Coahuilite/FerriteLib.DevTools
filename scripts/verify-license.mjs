import { verifyLicense } from './engine/license-core.mjs';
import { root, config, main, cli } from './tools-common.mjs';

await main(() => {
  cli(process.argv.slice(2));
  const { sha256, bytes } = verifyLicense({ repoRoot: root, expectedSha256: config.licenseSha256 });
  console.log('MPL-2.0 LICENSE verified: ' + bytes + ' bytes; SHA-256 ' + sha256);
});
