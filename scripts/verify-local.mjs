import fs from 'node:fs';
import path from 'node:path';
import { VerifyRunner } from './engine/verify-runner.mjs';
import { spawnStreaming, ENGINE_VERSION } from './engine/runtime.mjs';
import { root, main, cli, inputPath, json, lstat } from './tools-common.mjs';

await main(async () => {
  const flags = cli(process.argv.slice(2), ['ferritelib-neutral', 'log-directory']);
  const runner = new VerifyRunner({ repoRoot: root, logDirectory: flags['log-directory'] });
  function check(name, args, ready = true) {
    return runner.runCheck({
      name, ready, actionDescription: 'node ' + args.join(' '),
      fn: async () => {
        const res = await spawnStreaming(process.execPath, args, { cwd: root });
        return { exitCode: res.exitCode, output: [res.stdout, res.stderr].join('\n'), message: res.error?.message };
      },
    });
  }

  const license = await check('Pinned Tools license', ['scripts/verify-license.mjs']);
  const privacy = await check('Working tree privacy', ['scripts/privacy-audit.mjs']);
  const engine = await runner.runCheck({
    name: 'Frozen engine manifest', actionDescription: 'Verify engine version, file inventory, LF bytes and Node syntax',
    fn: async () => {
      const engineDir = path.join(root, 'scripts/engine');
      const manifest = json(path.join(engineDir, 'engine-manifest.json'));
      const actual = fs.readdirSync(engineDir).sort().join('\n');
      const expectedModules = [
        'archive', 'dist-stage', 'hooks', 'identity-bridge', 'license-core', 'mod-pack',
        'privacy-core', 'release-guard', 'runtime', 'software-pack', 'verify-runner',
      ].map((name) => name + '.mjs');
      if (manifest.schema_version !== '1' || manifest.engine_version !== ENGINE_VERSION ||
          manifest.line_endings !== 'LF' || !Array.isArray(manifest.modules) ||
          [...manifest.modules].sort().join('\n') !== expectedModules.sort().join('\n') ||
          [...expectedModules, 'engine-manifest.json'].sort().join('\n') !== actual) {
        throw new Error('Frozen engine manifest does not match its supported inventory.');
      }
      for (const name of [...expectedModules, 'engine-manifest.json']) {
        const file = path.join(engineDir, name);
        if (!lstat(file)?.isFile() || fs.readFileSync(file).includes(13)) {
          throw new Error('Invalid engine file or non-LF bytes: ' + name);
        }
        if (name.endsWith('.mjs')) {
          const result = await spawnStreaming(process.execPath, ['--check', file], { cwd: root });
          if (result.exitCode !== 0) throw new Error('Cannot parse engine file: ' + name + '\n' + result.stderr);
        }
      }
    },
  });

  if (flags['ferritelib-neutral']) {
    const carrier = inputPath(flags['ferritelib-neutral'], 'file');
    const args = ['--product', 'Offline', '--ferritelib-neutral', carrier];
    const relative = (name) => path.relative(root, path.join(runner.logsDir, name));
    const localBuild = relative('local-build');
    const publicBuild = relative('public-build');
    const ready = license && privacy && engine;
    const builtLocal = await check('Offline local build',
      ['scripts/build-tools.mjs', ...args, '--output-directory', localBuild], ready);
    const builtPublic = await check('Offline public build',
      ['scripts/build-tools.mjs', ...args, '--public-release', '--output-directory', publicBuild], ready);
    await check('Offline local fixed stage',
      ['scripts/stage-tools.mjs', ...args, '--build-directory', localBuild, '--stage-directory', relative('local-stage')], builtLocal);
    await check('Offline public ZIP with nested privacy gate',
      ['scripts/pack-release.mjs', '--product', 'Offline', '--build-directory', publicBuild,
        '--output-directory', relative('public-release'), '--version', 'v0.1.0'], builtPublic);
  }
  const summary = runner.writeSummary({
    not_run: flags['ferritelib-neutral'] ? [] : ['Offline local build', 'Offline public build', 'Offline local fixed stage', 'Offline public ZIP'],
  });
  if (!runner.ciMode) console.log('Verification summary: ' + path.join(runner.logsDir, 'summary.json'));
  if (summary.failures) process.exitCode = 1;
});
