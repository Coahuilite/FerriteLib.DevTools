import fs from 'node:fs';
import path from 'node:path';
import { createDeterministicZipFromDirectory } from './engine/archive.mjs';
import { assertNoReparseInTree } from './engine/dist-stage.mjs';
import {
  root, main, cli, required, assertNewDistDirectory, fixedDirectory, timestamp, companionFiles,
  copy, inputPath, json, lstat, putJson, regularFile, samePath,
} from './tools-common.mjs';

function copyTree(source, destination) {
  if (!lstat(source)?.isDirectory()) throw new Error('Expected directory: ' + source);
  assertNoReparseInTree(source);
  fs.cpSync(source, destination, { recursive: true, force: false, errorOnExist: true });
}

await main(() => {
  const flags = cli(process.argv.slice(2), [
    'stage-directory', 'legacy-tools-root', 'current-tools-root', 'legacy-fl-root', 'current-fl-root',
    'author-provider-root', 'author-registration-type', 'author-preview-id',
  ], [], ['evidence-file', 'evidence-files']);
  const output = assertNewDistDirectory(required(flags, 'stage-directory'));
  const profiles = [
    ['Legacy08', 'legacy-tools-root', 'legacy-fl-root'],
    ['Current09', 'current-tools-root', 'current-fl-root'],
  ];
  const pairs = profiles.map(([name, toolsKey, flKey]) => {
    const tools = inputPath(required(flags, toolsKey), 'directory');
    const ferriteLib = inputPath(required(flags, flKey), 'directory');
    const toolIdentity = json(path.join(tools, 'identity.json'));
    const flIdentity = json(path.join(ferriteLib, 'IDENTITY.json'));
    if (toolIdentity.profile !== name || flIdentity.profile !== name) throw new Error('Profile mismatch: ' + name);
    if (!samePath(toolIdentity.ferriteLibNative, path.join(ferriteLib, 'native17/FerriteLib.UiKit.dll')) ||
        !samePath(toolIdentity.ferriteLibNeutral, path.join(ferriteLib, 'neutral/FerriteLib.UiKit.dll'))) {
      throw new Error('Tools was not staged against this fixed FL pair: ' + name);
    }
    return { profile: name, tools, ferriteLib, toolIdentity, flIdentity };
  });

  const author = inputPath(required(flags, 'author-provider-root'), 'directory');
  const type = required(flags, 'author-registration-type');
  const page = required(flags, 'author-preview-id');
  const authorIdentity = json(path.join(author, 'IDENTITY.json'));
  if ((authorIdentity.profile ?? authorIdentity.preview?.profile) !== 'Legacy08') {
    throw new Error('The bundled first author must match Legacy08.');
  }
  const registrations = Object.hasOwn(authorIdentity, 'assembly')
    ? [{ assembly: 'author/' + authorIdentity.assembly.replace(/\\/g, '/'), type }]
    : authorIdentity.preview.providers.map((item) => ({
        assembly: 'author/provider/' + path.win32.basename(item.path), type: item.type,
      }));
  if (!registrations.some((entry) => entry.type === type)) {
    throw new Error('Requested author registration is absent from the complete candidate.');
  }
  if (registrations.some((entry) => !/^author\/provider\/[^/:\\]+\.dll$/i.test(entry.assembly) ||
      typeof entry.type !== 'string' || !entry.type.trim())) {
    throw new Error('Each author registration must reference a bundled provider DLL and type.');
  }

  const evidence = [flags['evidence-file'], flags['evidence-files']].flat().filter(Boolean)
    .map((file) => inputPath(file, 'file'));
  if (new Set(evidence.map((file) => path.basename(file).toLowerCase())).size !== evidence.length) {
    throw new Error('Evidence basenames must be distinct.');
  }
  const now = timestamp(undefined, { local: true });
  const product = 'FerriteLib UiKit Offline Workbench';

  const stage = fixedDirectory(output, 'stage-workbench', (draft) => {
    const stagedProfiles = {};
    function zipTree(sourceDir, relativeZip) {
      assertNoReparseInTree(sourceDir);
      createDeterministicZipFromDirectory({ sourceDir, zipPath: path.join(draft, relativeZip), utcTimestamp: now });
    }
    for (const { profile, tools, ferriteLib } of pairs) {
      for (const target of ['headless', 'native17', 'FerriteLibUiKitTools']) {
        const source = path.join(tools, target);
        if (target === 'FerriteLibUiKitTools' && !lstat(source)) continue;
        copyTree(source, path.join(draft, profile, 'Tools', target));
      }
      for (const target of ['neutral', 'native17', 'net472']) {
        const source = path.join(ferriteLib, target, 'FerriteLib.UiKit.dll');
        if (target === 'net472' && !lstat(source)) continue;
        copy(regularFile(source), path.join(draft, profile, 'FerriteLib', target, 'FerriteLib.UiKit.dll'));
      }
      const sourceDir = path.join(ferriteLib, 'source-form');
      zipTree(sourceDir, 'sources/' + profile + '/FerriteLib-source.zip');
      copy(path.join(ferriteLib, 'IDENTITY.json'), path.join(draft, 'sources', profile, 'FerriteLib-identity.json'));
      copy(path.join(sourceDir, 'LICENSE'), path.join(draft, 'sources', profile, 'FerriteLib-LICENSE'));
      copy(path.join(tools, 'identity.json'), path.join(draft, 'sources', profile, 'Tools-identity.json'));
      stagedProfiles[profile] = {
        nativeServer: profile + '/Tools/native17/FerriteLib.UiKit.Tools.Native17.dll',
        headlessServer: profile + '/Tools/headless/FerriteLib.UiKit.Tools.Headless.dll',
        nativeCarrier: profile + '/FerriteLib/native17/FerriteLib.UiKit.dll',
        neutralCarrier: profile + '/FerriteLib/neutral/FerriteLib.UiKit.dll',
        defaultPage: profile === 'Legacy08' ? page : 'tools.components',
        registrations: profile === 'Legacy08' ? registrations : [],
      };
      regularFile(path.join(draft, stagedProfiles[profile].nativeServer));
      regularFile(path.join(draft, stagedProfiles[profile].headlessServer));
    }

    const providerDir = path.join(author, 'provider');
    assertNoReparseInTree(providerDir);
    for (const entry of fs.readdirSync(providerDir, { withFileTypes: true })) {
      if (!entry.isFile()) continue;
      if (/^(FerriteLib|Unity|Assembly-CSharp|RimWorld|Waylith)/i.test(entry.name)) {
        throw new Error('An author must not bundle a carrier or game assets.');
      }
      if (/\.(dll|json|pdb)$/i.test(entry.name)) copy(path.join(providerDir, entry.name), path.join(draft, 'author/provider', entry.name));
    }
    for (const entry of registrations) regularFile(path.join(draft, entry.assembly));
    copyTree(path.join(author, 'author'), path.join(draft, 'author/baseline'));
    for (const file of ['IDENTITY.json', 'USE-zh.md']) copy(path.join(author, file), path.join(draft, 'author', file));
    zipTree(path.join(author, 'source-form'), 'sources/Author-source.zip');
    copy(path.join(pairs[1].tools, 'source-form.zip'), path.join(draft, 'sources/Tools-source.zip'));
    for (const file of [...companionFiles, 'scripts/Start-UiKitWorkbench.ps1']) {
      copy(path.join(root, file), path.join(draft, path.basename(file)));
    }
    for (const file of evidence) copy(file, path.join(draft, 'evidence', path.basename(file)));
    putJson(path.join(draft, 'workbench.json'), { product, nativeBuild: '1.7/current-local-interfaces', profiles: stagedProfiles });
    putJson(path.join(draft, 'identity.json'), {
      product, localOnly: true, gameAssetsIncluded: false, inputs: pairs,
      authorProvider: author, authorIdentity, createdAt: now.toISOString(),
    });
  });
  console.log(stage);
});
