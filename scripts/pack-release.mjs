import fs from 'node:fs';
import path from 'node:path';
import { verifyLicense } from './engine/license-core.mjs';
import { parseReleaseTag } from './engine/release-guard.mjs';
import { buildDeterministicZipBuffer } from './engine/archive.mjs';
import { sha256Buffer } from './engine/runtime.mjs';
import { assertNoReparseInAncestors } from './engine/dist-stage.mjs';
import {
  root, config, main, cli, choice, required, publicProducts, profiles, configurations, publicBuildReceipt, assemblyPrefix,
  lstat, inputPath, regularFile, json, timestamp, assertNewDistDirectory, fixedDirectory, companionFiles, toolsAssemblyIdentity,
} from './tools-common.mjs';
import { sourceFormFiles, sourceFormArchive } from './tools-source-form.mjs';
import { assetBase, publicBuildFiles, auditToolsRelease, modFolder } from './tools-release-content.mjs';

await main(() => {
  const flags = cli(process.argv.slice(2), ['product', 'build-directory', 'output-directory', 'version', 'timestamp']);
  const product = choice(flags, 'product', publicProducts);
  const tag = parseReleaseTag(required(flags, 'version')).tag;
  const output = assertNewDistDirectory(required(flags, 'output-directory'));
  const buildRoot = inputPath(required(flags, 'build-directory'), 'directory');
  if (['identity.json', 'workbench.json', 'checks', 'evidence', modFolder].some((name) => lstat(path.join(buildRoot, name)))) {
    throw new Error('Fixed stage and workbench directories cannot be public release inputs.');
  }
  const receiptPath = path.join(buildRoot, publicBuildReceipt);
  if (!lstat(receiptPath)?.isFile()) throw new Error('Expected a --public-release build root with its ' + publicBuildReceipt + '.');
  const receipt = json(receiptPath);
  const { profile, configuration } = receipt;
  if (receipt.schemaVersion !== 1 || receipt.product !== product || !profiles.includes(profile) || !configurations.includes(configuration)) {
    throw new Error('Public build receipt does not match requested product/configuration.');
  }
  const utc = timestamp(flags.timestamp);
  verifyLicense({ repoRoot: root, expectedSha256: config.licenseSha256 });

  const base = assetBase(product, tag);
  const archive = base + '.zip';
  let stats;
  const staged = fixedDirectory(output, 'pack-release', (draft) => {
    const pkg = path.join(draft, base);
    const files = new Map();
    function add(name, data) {
      if (files.has(name)) throw new Error('Duplicate public archive path: ' + name);
      const dest = path.join(pkg, name);
      fs.mkdirSync(path.dirname(dest), { recursive: true });
      fs.writeFileSync(dest, data, { flag: 'wx' });
      files.set(name, data);
      return dest;
    }
    const rows = [];
    const binaries = publicBuildFiles(product);
    if (!Array.isArray(receipt.files) || receipt.files.length !== binaries.length) throw new Error('Invalid public build file receipt.');
    let compatibility;
    for (const { buildPath, relativePath } of binaries) {
      const src = path.join(buildRoot, configuration, profile, buildPath);
      assertNoReparseInAncestors(buildRoot, src);
      const data = fs.readFileSync(regularFile(src));
      const stamped = receipt.files.find((row) => row.path === buildPath);
      if (!stamped || stamped.bytes !== data.length || stamped.sha256 !== sha256Buffer(data)) {
        throw new Error('File changed since --public-release build: ' + buildPath);
      }
      const dest = add(relativePath, data);
      if (!relativePath.endsWith('.dll')) continue;
      const core = path.basename(relativePath) === assemblyPrefix + '.dll';
      const id = toolsAssemblyIdentity(dest, { core });
      if (id.configuration !== configuration) throw new Error('Assembly configuration differs from public build receipt: ' + relativePath);
      if (core) {
        if (id.contract.profile !== profile) throw new Error('ToolsCompatibility profile does not match public build receipt.');
        compatibility = { ...id.contract, ...id.compatibility };
      }
      rows.push({ path: relativePath, mvid: id.mvid });
    }
    if (product === 'Game17') {
      for (const name of ['About/About.xml', 'LoadFolders.xml']) add(modFolder + '/' + name, fs.readFileSync(path.join(root, name)));
    }
    for (const name of companionFiles) add(path.basename(name), fs.readFileSync(path.join(root, name)));
    const sourceFiles = sourceFormFiles(true);
    add('source-form.zip', sourceFormArchive(sourceFiles, utc));
    add('source-files.txt', Buffer.from(sourceFiles.join('\n') + '\n'));

    const assemblyRows = new Map(rows.map((row) => [row.path, row.mvid]));
    const identity = {
      product, profile, version: tag, ToolsCompatibility: compatibility,
      files: [...files.keys()].sort().map((name) => {
        const data = files.get(name);
        const mvid = assemblyRows.get(name);
        return { path: name, ...(mvid ? { mvid } : {}), sha256: sha256Buffer(data), bytes: data.length };
      }),
    };
    add('identity.json', Buffer.from(JSON.stringify(identity, null, 2) + '\n'));

    const zip = buildDeterministicZipBuffer([...files].map(([name, data]) => ({ name: base + '/' + name, data })), utc);
    const zipPath = path.join(draft, archive);
    fs.writeFileSync(zipPath, zip, { flag: 'wx' });
    const readback = fs.readFileSync(zipPath);
    stats = { ...auditToolsRelease(readback, product, tag), sha256: sha256Buffer(readback), bytes: readback.length };
  });
  console.log(JSON.stringify({ product, archive: path.join(staged, archive), ...stats }, null, 2));
});
