import fs from 'node:fs';
import path from 'node:path';
import { assertNoReparseInAncestors } from './engine/dist-stage.mjs';
import { buildDeterministicZipBuffer } from './engine/archive.mjs';
import { listFiles, regularFile, root } from './tools-common.mjs';

const msbuildProjects = [
  'FerriteLib.DevTools', 'FerriteLib.DevTools.Headless',
  'FerriteLib.DevTools.Native17', 'FerriteLib.DevTools.Game17',
];

const commonSourceFiles = [
  '.gitattributes', '.gitignore', 'AGENTS.md', 'README.md', 'MEMORY.md', 'LESSONS.md', 'Directory.Build.props',
  'FerriteLib.local.props.example', 'About/About.xml', 'LoadFolders.xml', 'LICENSE', 'THIRD-PARTY-NOTICES.md',
  'tools/DevTools.Arguments.psm1', 'tools/DevTools.Client.psm1',
  'scripts/build-tools.ps1', 'scripts/stage-tools.ps1', 'scripts/check-layout.ps1',
  'scripts/Tools.BuildSupport.psm1', 'scripts/privacy-audit.ps1',
  'scripts/build-tools.mjs', 'scripts/stage-tools.mjs',
  'scripts/pack-release.mjs', 'scripts/verify-release.mjs', 'scripts/verify-local.mjs',
  'scripts/install-hooks.mjs', 'scripts/verify-license.mjs', 'scripts/privacy-audit.mjs',
  'scripts/tools-common.mjs', 'scripts/tools-source-form.mjs', 'scripts/tools-release-content.mjs',
  'scripts/githooks/pre-push', 'scripts/repo.config.json',
  'scripts/engine/engine-manifest.json', 'scripts/engine/archive.mjs', 'scripts/engine/dist-stage.mjs',
  'scripts/engine/hooks.mjs', 'scripts/engine/identity-bridge.mjs', 'scripts/engine/license-core.mjs',
  'scripts/engine/mod-pack.mjs', 'scripts/engine/privacy-core.mjs', 'scripts/engine/release-guard.mjs',
  'scripts/engine/runtime.mjs', 'scripts/engine/software-pack.mjs', 'scripts/engine/verify-runner.mjs',
];

// Public corresponding source is closed independently of the local checkout
// and Git index. Update the inventory when adding or renaming sources or docs.
const publicProjectAndDocsFiles = [
  'Source/FerriteLib.DevTools.Game17/FerriteLib.DevTools.Game17.csproj',
  'Source/FerriteLib.DevTools.Game17/ToolsMod.cs',
  'Source/FerriteLib.DevTools.Headless/FerriteLib.DevTools.Headless.csproj',
  'Source/FerriteLib.DevTools.Headless/Program.cs',
  'Source/FerriteLib.DevTools.Native17/FerriteLib.DevTools.Native17.csproj',
  'Source/FerriteLib.DevTools.Native17/LocalNativeBuild.cs',
  'Source/FerriteLib.DevTools.Native17/LocalUiBridge.cs',
  'Source/FerriteLib.DevTools.Native17/NativeFrameExporter.cs',
  'Source/FerriteLib.DevTools.Native17/NativeInputFrame.cs',
  'Source/FerriteLib.DevTools.Native17/PreviewBehaviour.TargetEditor.cs',
  'Source/FerriteLib.DevTools.Native17/PreviewBehaviour.cs',
  'Source/FerriteLib.DevTools.Native17/Program.cs',
  'Source/FerriteLib.DevTools.Native17/VirtualStage.cs',
  'Source/FerriteLib.DevTools/BoundedResults.cs',
  'Source/FerriteLib.DevTools/ComponentPage.cs',
  'Source/FerriteLib.DevTools/DocumentCallMeasurement.cs',
  'Source/FerriteLib.DevTools/FerriteLib.DevTools.csproj',
  'Source/FerriteLib.DevTools/IToolsDocumentPage.cs',
  'Source/FerriteLib.DevTools/IToolsFrameExporter.cs',
  'Source/FerriteLib.DevTools/IToolsPreviewProvider.cs',
  'Source/FerriteLib.DevTools/IToolsStage.cs',
  'Source/FerriteLib.DevTools/StructuralEnvironment.cs',
  'Source/FerriteLib.DevTools/ToolsApplication.Development.cs',
  'Source/FerriteLib.DevTools/ToolsApplication.Documents.cs',
  'Source/FerriteLib.DevTools/ToolsApplication.Session.cs',
  'Source/FerriteLib.DevTools/ToolsApplication.Windows.cs',
  'Source/FerriteLib.DevTools/ToolsApplication.cs',
  'Source/FerriteLib.DevTools/ToolsCompatibility.cs',
  'Source/FerriteLib.DevTools/ToolsPage.cs',
  'Source/FerriteLib.DevTools/ToolsWorkspace.Connection.cs',
  'Source/FerriteLib.DevTools/ToolsWorkspace.Cost.cs',
  'Source/FerriteLib.DevTools/ToolsWorkspace.Export.cs',
  'Source/FerriteLib.DevTools/ToolsWorkspace.Hit.cs',
  'Source/FerriteLib.DevTools/ToolsWorkspace.OwnerSamples.cs',
  'Source/FerriteLib.DevTools/ToolsWorkspace.Sampling.cs',
  'Source/FerriteLib.DevTools/ToolsWorkspace.cs',
  'Source/FerriteLib.DevTools/Transport/JsonRpcStream.cs',
  'Source/FerriteLib.DevTools/Transport/LocalPipeTransport.cs',
  'Source/FerriteLib.DevTools/Xml/Components.xml',
  'Source/FerriteLib.DevTools/Xml/Inspector.xml',
  'Source/FerriteLib.DevTools/Xml/Style.xml',
  'Source/FerriteLib.DevTools/Xml/Tools.xml',
  'docs/ARCHITECTURE.md',
  'docs/CAPABILITIES.md',
  'docs/DEPENDENCIES.md',
  'docs/EXPANSION-PLAN.md',
  'docs/MIGRATION.md',
  'docs/PROTOCOL.md',
  'docs/USE.md',
  'docs/VIRTUAL-STAGE.md',
  'docs/decisions.md',
  'docs/specification.md',
];

export function sourceFormFiles(isPublic) {
  if (isPublic) return [...commonSourceFiles, ...publicProjectAndDocsFiles].sort();
  const sources = msbuildProjects.flatMap((project) =>
    listFiles(path.join(root, 'Source', project), {
      exclude: (entry) => /^(bin|obj)$/i.test(entry.name) && entry.isDirectory(),
    }).map(({ name }) => 'Source/' + project + '/' + name));
  const docs = fs.readdirSync(path.join(root, 'docs'), { withFileTypes: true })
    .filter((entry) => entry.isFile()).map((entry) => 'docs/' + entry.name);
  return [...commonSourceFiles, ...sources, ...docs].sort();
}

export function sourceFormArchive(files, utcTimestamp) {
  return buildDeterministicZipBuffer(files.map((name) => {
    const filePath = path.join(root, name);
    assertNoReparseInAncestors(root, filePath);
    return { name, filePath: regularFile(filePath) };
  }), utcTimestamp);
}
