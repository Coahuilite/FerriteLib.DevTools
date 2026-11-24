import { installGitHooks } from './engine/hooks.mjs';
import { runGitSync } from './engine/runtime.mjs';
import { root, main, cli } from './tools-common.mjs';

await main(() => {
  cli(process.argv.slice(2));
  const expected = 'scripts/githooks';
  const local = runGitSync(root, ['config', '--local', '--get-all', 'core.hooksPath']);
  const effective = runGitSync(root, ['config', '--get', 'core.hooksPath']);
  for (const found of [local, effective]) {
    if (found.exitCode !== 0 && (found.exitCode !== 1 || found.stderr.trim())) {
      throw new Error('Could not inspect core.hooksPath; no Git configuration was changed.');
    }
    if (found.exitCode === 0 && found.stdout.replace(/\r?\n$/, '') !== expected) {
      throw new Error('An unexpected core.hooksPath requires manual reconciliation before installation.');
    }
  }
  const result = installGitHooks({ repoRoot: root, expectedHooksPath: expected, writeRuntimeKey: false });
  for (const action of result.actions) console.log(action);
});
