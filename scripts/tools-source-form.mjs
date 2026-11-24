import fs from 'node:fs';
import path from 'node:path';
import { assertNoReparseInAncestors } from './engine/dist-stage.mjs';
import { buildDeterministicZipBuffer } from './engine/archive.mjs';
import { listFiles, regularFile, root } from './tools-common.mjs';

const msbuildProjects = [
  'FerriteLib.UiKit.Tools', 'FerriteLib.UiKit.Tools.Headless',
  'FerriteLib.UiKit.Tools.Native17', 'FerriteLib.UiKit.Tools.Game17',
];

const commonSourceFiles = [
  '.gitattributes', '.gitignore', 'AGENTS.md', 'README.md', 'Directory.Build.props',
  'FerriteLib.local.props.example', 'About/About.xml', 'LoadFolders.xml', 'LICENSE', 'THIRD-PARTY-NOTICES.md',
  'tools/UiKitTools.Arguments.psm1', 'tools/UiKitTools.Client.psm1',
  'scripts/build-tools.ps1', 'scripts/stage-tools.ps1', 'scripts/stage-workbench.ps1',
  'scripts/Start-UiKitWorkbench.ps1', 'scripts/Tools.BuildSupport.psm1', 'scripts/privacy-audit.ps1',
  'scripts/build-tools.mjs', 'scripts/stage-tools.mjs', 'scripts/stage-workbench.mjs',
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
  'Source/FerriteLib.UiKit.Tools.Game17/FerriteLib.UiKit.Tools.Game17.csproj',
  'Source/FerriteLib.UiKit.Tools.Game17/ToolsMod.cs',
  'Source/FerriteLib.UiKit.Tools.Headless/FerriteLib.UiKit.Tools.Headless.csproj',
  'Source/FerriteLib.UiKit.Tools.Headless/Program.cs',
  'Source/FerriteLib.UiKit.Tools.Native17/FerriteLib.UiKit.Tools.Native17.csproj',
  'Source/FerriteLib.UiKit.Tools.Native17/LocalNativeBuild.cs',
  'Source/FerriteLib.UiKit.Tools.Native17/LocalUiBridge.cs',
  'Source/FerriteLib.UiKit.Tools.Native17/NativeFrameExporter.cs',
  'Source/FerriteLib.UiKit.Tools.Native17/PreviewBehaviour.TargetEditor.cs',
  'Source/FerriteLib.UiKit.Tools.Native17/PreviewBehaviour.cs',
  'Source/FerriteLib.UiKit.Tools.Native17/Program.cs',
  'Source/FerriteLib.UiKit.Tools.Native17/VirtualStage.cs',
  'Source/FerriteLib.UiKit.Tools/BoundedResults.cs',
  'Source/FerriteLib.UiKit.Tools/ComponentPage.cs',
  'Source/FerriteLib.UiKit.Tools/DocumentCallMeasurement.cs',
  'Source/FerriteLib.UiKit.Tools/FerriteLib.UiKit.Tools.csproj',
  'Source/FerriteLib.UiKit.Tools/IToolsDocumentPage.cs',
  'Source/FerriteLib.UiKit.Tools/IToolsFrameExporter.cs',
  'Source/FerriteLib.UiKit.Tools/IToolsPreviewProvider.cs',
  'Source/FerriteLib.UiKit.Tools/IToolsStage.cs',
  'Source/FerriteLib.UiKit.Tools/StructuralEnvironment.cs',
  'Source/FerriteLib.UiKit.Tools/ToolsApplication.Development.cs',
  'Source/FerriteLib.UiKit.Tools/ToolsApplication.Documents.cs',
  'Source/FerriteLib.UiKit.Tools/ToolsApplication.Session.cs',
  'Source/FerriteLib.UiKit.Tools/ToolsApplication.Windows.cs',
  'Source/FerriteLib.UiKit.Tools/ToolsApplication.cs',
  'Source/FerriteLib.UiKit.Tools/ToolsCompatibility.cs',
  'Source/FerriteLib.UiKit.Tools/ToolsPage.cs',
  'Source/FerriteLib.UiKit.Tools/ToolsWorkspace.Connection.cs',
  'Source/FerriteLib.UiKit.Tools/ToolsWorkspace.Cost.cs',
  'Source/FerriteLib.UiKit.Tools/ToolsWorkspace.Export.cs',
  'Source/FerriteLib.UiKit.Tools/ToolsWorkspace.Hit.cs',
  'Source/FerriteLib.UiKit.Tools/ToolsWorkspace.OwnerSamples.cs',
  'Source/FerriteLib.UiKit.Tools/ToolsWorkspace.Sampling.cs',
  'Source/FerriteLib.UiKit.Tools/ToolsWorkspace.cs',
  'Source/FerriteLib.UiKit.Tools/Transport/JsonRpcStream.cs',
  'Source/FerriteLib.UiKit.Tools/Transport/LocalPipeTransport.cs',
  'Source/FerriteLib.UiKit.Tools/Xml/Components.xml',
  'Source/FerriteLib.UiKit.Tools/Xml/Inspector.xml',
  'Source/FerriteLib.UiKit.Tools/Xml/Style.xml',
  'Source/FerriteLib.UiKit.Tools/Xml/Tools.xml',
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
