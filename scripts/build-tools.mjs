import fs from 'node:fs';
import path from 'node:path';
import { runSync } from './engine/runtime.mjs';
import {
  root, main, cli, required, choice, configurations, profiles, products, publicProducts,
  inputPath, assertNewDistDirectory, publicBuildReceipt, putJson, assemblyPrefix,
} from './tools-common.mjs';
import { publicBuildFiles, fileReceipt } from './tools-release-content.mjs';

await main(() => {
  const flags = cli(process.argv.slice(2), [
    'product', 'tools-profile', 'configuration', 'output-directory', 'native-output-directory',
    'ferritelib-neutral', 'ferritelib-native', 'rimworld17-dir',
  ], ['window-shell', 'coordinate-hit-test', 'owner-sampling', 'public-release']);
  const product = choice(flags, 'product', flags['public-release'] ? publicProducts : products,
    flags['public-release'] ? undefined : 'All');
  const profile = choice(flags, 'tools-profile', profiles, 'Current09');
  const configuration = choice(flags, 'configuration', configurations, 'Release');
  const output = flags['output-directory'];
  const publicRelease = flags['public-release'];
  let buildRoot = output ? path.resolve(output) : path.join(root, 'dist/build');
  const common = [];

  if (flags['owner-sampling']) {
    if (profile !== 'Current09' || !output) throw new Error('--owner-sampling requires Current09 and an independent --output-directory.');
    common.push('-p:ToolsOwnerSampling=true');
  }
  if (flags['coordinate-hit-test']) {
    if (!flags['window-shell']) throw new Error('--coordinate-hit-test requires --window-shell and its paired carrier.');
    common.push('-p:ToolsCoordinateHitTest=true');
  }
  if (flags['window-shell']) {
    if (profile !== 'Current09' || !output) throw new Error('--window-shell requires Current09, an independent --output-directory and its paired carrier.');
    common.push('-p:ToolsWindowShell=true');
  }

  if (publicRelease) {
    buildRoot = assertNewDistDirectory(required(flags, 'output-directory'));
    if (flags['native-output-directory'] || (product === 'Offline' && (flags['ferritelib-native'] || flags['rimworld17-dir']))) {
      throw new Error('Public Offline builds only Headless; public Game17 builds only the mod. Use local build for Native17.');
    }
    common.push('-p:UseAppHost=false', '-p:DebugType=none', '-p:DebugSymbols=false', '-p:Deterministic=true');
  }
  if (output) common.push('-p:ToolsBuildRoot=' + buildRoot);

  const neutral = product !== 'Game17' ? inputPath(required(flags, 'ferritelib-neutral'), 'file') : null;
  const native = (product === 'Game17' || flags['ferritelib-native'])
    ? inputPath(required(flags, 'ferritelib-native'), 'file') : null;
  const game = native ? inputPath(required(flags, 'rimworld17-dir'), 'directory') : null;

  if (publicRelease) {
    fs.mkdirSync(path.dirname(buildRoot), { recursive: true });
    fs.mkdirSync(buildRoot);
  }

  function build(name, carrier, extra = []) {
    const project = name === 'Tools' ? assemblyPrefix : assemblyPrefix + '.' + name;
    const args = [
      'build', 'Source/' + project + '/' + project + '.csproj', '-c', configuration,
      '-p:ToolsProfile=' + profile, '-p:FerriteLibInput=' + carrier, '--nologo', '-v:minimal',
      ...common, ...extra,
    ];
    const dotnet = process.env.SCRIPT_ENGINE_DOTNET_EXE || (process.platform === 'win32' ? 'dotnet.exe' : 'dotnet');
    const result = runSync(dotnet, args, { cwd: root, timeoutMs: 600000 });
    if (result.stdout) process.stdout.write(result.stdout);
    if (result.stderr) process.stderr.write(result.stderr);
    if (result.exitCode !== 0) throw Object.assign(new Error(name + ' product build failed.'), { exitCode: result.exitCode });
  }

  if (neutral) build('Headless', neutral);
  if (native) {
    if (product === 'Game17') build('Tools', native);
    const tools = path.join(buildRoot, configuration, profile, 'tools', assemblyPrefix + '.dll');
    const gameArguments = ['-p:ToolsInput=' + tools, '-p:RimWorld17Dir=' + game];
    if (product !== 'Game17') {
      const extra = flags['native-output-directory'] ? ['-p:OutputPath=' + path.resolve(flags['native-output-directory']) + '/'] : [];
      build('Native17', native, [...gameArguments, ...extra]);
    }
    if (product !== 'Offline') build('Game17', native, gameArguments);
  }

  if (publicRelease) {
    const files = publicBuildFiles(product).map(({ buildPath }) =>
      fileReceipt(buildPath, path.join(buildRoot, configuration, profile, buildPath)));
    putJson(path.join(buildRoot, publicBuildReceipt), { schemaVersion: 1, product, profile, configuration, files });
    console.log('Public ' + product + ' build: ' + buildRoot);
  }
});
