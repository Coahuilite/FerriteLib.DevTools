import fs from 'node:fs';
import path from 'node:path';
import {
  root, main, cli, choice, required, configurations, profiles, products, assemblyPrefix, publicBuildReceipt,
  assertNewDistDirectory, fixedDirectory, timestamp, companionFiles, copy, inputPath, lstat, putJson, sourceGitIdentity, toolsAssemblyIdentity,
} from './tools-common.mjs';
import { sourceFormFiles, sourceFormArchive } from './tools-source-form.mjs';

await main(() => {
  const flags = cli(process.argv.slice(2), [
    'stage-directory', 'ferritelib-neutral', 'ferritelib-native', 'native-build-directory', 'build-directory',
    'product', 'check-directory', 'tools-profile', 'configuration',
  ]);
  const output = assertNewDistDirectory(required(flags, 'stage-directory'));
  const product = choice(flags, 'product', products, 'All');
  const profile = choice(flags, 'tools-profile', profiles, 'Current09');
  const configuration = choice(flags, 'configuration', configurations, 'Release');
  const neutral = flags['ferritelib-neutral'] ? inputPath(flags['ferritelib-neutral'], 'file') : null;
  const native = flags['ferritelib-native'] ? inputPath(flags['ferritelib-native'], 'file') : null;
  if (product !== 'Game17' && !neutral) throw new Error('Offline/headless staging requires --ferritelib-neutral.');
  if (product === 'Game17' && !native) throw new Error('Game17 staging requires its explicit --ferritelib-native.');
  const selected = product === 'Game17' ? ['game17'] : ['headless'];
  if (native && product !== 'Game17') {
    selected.push('native17');
    if (product === 'All') selected.push('game17');
  }
  const buildRoot = path.resolve(flags['build-directory'] ?? path.join(root, 'dist/build'));
  if (lstat(path.join(buildRoot, publicBuildReceipt))) throw new Error('A public build is not a local fixed build; use pack-release.');
  const builds = selected.map((target) => [
    target, inputPath((target === 'native17' && flags['native-build-directory'])
      ? flags['native-build-directory'] : path.join(buildRoot, configuration, profile, target), 'directory'),
  ]);
  const checks = flags['check-directory'] ? inputPath(flags['check-directory'], 'directory') : null;
  const now = timestamp(undefined, { local: true });
  const sourceFiles = sourceFormFiles(false);

  const stage = fixedDirectory(output, 'stage-tools', (draft) => {
    const modRoot = path.join(draft, 'FerriteLibUiKitTools');
    if (selected.includes('game17')) {
      fs.cpSync(path.join(root, 'About'), path.join(modRoot, 'About'), { recursive: true, force: false, errorOnExist: true });
      copy(path.join(root, 'LoadFolders.xml'), path.join(modRoot, 'LoadFolders.xml'));
    }
    const assemblies = [];
    for (const [target, build] of builds) {
      const destination = target === 'game17' ? path.join(modRoot, '1.7/Assemblies') : path.join(draft, target);
      fs.mkdirSync(destination, { recursive: true });
      for (const file of fs.readdirSync(build, { withFileTypes: true })) {
        if (!file.isFile() || !file.name.toLowerCase().startsWith(assemblyPrefix.toLowerCase())) continue;
        const dest = path.join(destination, file.name);
        copy(path.join(build, file.name), dest);
        if (!/\.dll$/i.test(file.name)) continue;
        const core = file.name.toLowerCase() === (assemblyPrefix + '.dll').toLowerCase();
        const id = toolsAssemblyIdentity(dest, { core, requireContract: false });
        assemblies.push({
          product: target, file: file.name, bytes: fs.statSync(dest).size,
          assembly: id.fullName, module: id.mvid, ...id.compatibility,
          ToolsCompatibility: id.contract && { ...id.contract, ...id.compatibility },
        });
      }
    }
    for (const file of companionFiles) copy(path.join(root, file), path.join(draft, path.basename(file)));
    if (checks) {
      fs.mkdirSync(path.join(draft, 'checks'));
      for (const entry of fs.readdirSync(checks, { withFileTypes: true })) {
        if (entry.isFile() && /\.(log|jsonl|json|png)$/i.test(entry.name)) {
          copy(path.join(checks, entry.name), path.join(draft, 'checks', entry.name));
        }
      }
    }
    fs.writeFileSync(path.join(draft, 'source-form.zip'), sourceFormArchive(sourceFiles, now), { flag: 'wx' });
    fs.writeFileSync(path.join(draft, 'source-files.txt'), sourceFiles.join('\n') + '\n', { flag: 'wx' });
    putJson(path.join(draft, 'identity.json'), {
      product: 'FerriteLib UiKit Tools', delivery: product, products: selected, createdAt: now.toISOString(),
      sourceRoot: path.resolve(root), ...sourceGitIdentity(), configuration, profile,
      ferriteLibNeutral: neutral, ferriteLibNative: native, flIncluded: false, gameAssetsIncluded: false, assemblies,
    });
  });
  console.log(stage);
});
