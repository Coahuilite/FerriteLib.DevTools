# 独立 Tools 源迁移

唯一活动根为 ferritelib_uikit_tools，正式名 FerriteLib.UiKit.Tools。来源为同级旧 ferritelib_uikit_demo 的实际文件，而非只取 HEAD 或 tracked 清单。旧 HEAD 82664a1 仅用于追溯；四项目当时为 untracked，About/LoadFolders/gitignore/README 已有 dirty。

## 迁入的实际四项目

以下全部源文件按实际字节复制，未改 C#/XML、程序集名、注册接口或原版本门。bin/obj 不迁入：

- `Source/FerriteLib.UiKit.Tools/BoundedResults.cs`
- `Source/FerriteLib.UiKit.Tools/ComponentPage.cs`
- `Source/FerriteLib.UiKit.Tools/FerriteLib.UiKit.Tools.csproj`
- `Source/FerriteLib.UiKit.Tools/IToolsDocumentPage.cs`
- `Source/FerriteLib.UiKit.Tools/IToolsFrameExporter.cs`
- `Source/FerriteLib.UiKit.Tools/IToolsPreviewProvider.cs`
- `Source/FerriteLib.UiKit.Tools/StructuralEnvironment.cs`
- `Source/FerriteLib.UiKit.Tools/ToolsApplication.cs`
- `Source/FerriteLib.UiKit.Tools/ToolsApplication.Development.cs`
- `Source/FerriteLib.UiKit.Tools/ToolsApplication.Documents.cs`
- `Source/FerriteLib.UiKit.Tools/ToolsApplication.Session.cs`
- `Source/FerriteLib.UiKit.Tools/ToolsCompatibility.cs`
- `Source/FerriteLib.UiKit.Tools/ToolsPage.cs`
- `Source/FerriteLib.UiKit.Tools/ToolsWorkspace.Connection.cs`
- `Source/FerriteLib.UiKit.Tools/ToolsWorkspace.Cost.cs`
- `Source/FerriteLib.UiKit.Tools/ToolsWorkspace.cs`
- `Source/FerriteLib.UiKit.Tools/ToolsWorkspace.Export.cs`
- `Source/FerriteLib.UiKit.Tools/ToolsWorkspace.Sampling.cs`
- `Source/FerriteLib.UiKit.Tools/Transport/JsonRpcStream.cs`
- `Source/FerriteLib.UiKit.Tools/Transport/LocalPipeTransport.cs`
- `Source/FerriteLib.UiKit.Tools/Xml/Components.xml`
- `Source/FerriteLib.UiKit.Tools/Xml/Inspector.xml`
- `Source/FerriteLib.UiKit.Tools/Xml/Style.xml`
- `Source/FerriteLib.UiKit.Tools/Xml/Tools.xml`
- `Source/FerriteLib.UiKit.Tools.Headless/FerriteLib.UiKit.Tools.Headless.csproj`
- `Source/FerriteLib.UiKit.Tools.Headless/Program.cs`
- `Source/FerriteLib.UiKit.Tools.Native17/FerriteLib.UiKit.Tools.Native17.csproj`
- `Source/FerriteLib.UiKit.Tools.Native17/LocalNativeBuild.cs`
- `Source/FerriteLib.UiKit.Tools.Native17/LocalUiBridge.cs`
- `Source/FerriteLib.UiKit.Tools.Native17/NativeFrameExporter.cs`
- `Source/FerriteLib.UiKit.Tools.Native17/PreviewBehaviour.cs`
- `Source/FerriteLib.UiKit.Tools.Native17/Program.cs`
- `Source/FerriteLib.UiKit.Tools.Game17/FerriteLib.UiKit.Tools.Game17.csproj`
- `Source/FerriteLib.UiKit.Tools.Game17/ToolsMod.cs`

## 入口、文档与许可

- build-tools、Start-UiKitWorkbench、stage-tools、stage-workbench 及 UiKitTools.Client 迁入；build/启动/客户端维持现有参数与原交互语义。
- stage-tools 的源包补全许可/工程文档，不再读取旧 dirty patch；初次无 Git 也可固定本地输出。stage-workbench 追加消费完整 C4 作者清单，原 u1 结构仍保留。
- About/About.xml、LoadFolders.xml 按源侧当前字节复制，开发伴随 mod 的 packageId 与 1.7 入口不改。
- USE/PROTOCOL/EXPANSION-PLAN/decisions 迁入并按当前独立项目修订；CAPABILITIES 重编为当前能力、原证据适用范围与未验边界。README 从构建/使用开始，新增架构、显式依赖、后续舞台和维护规则。
- MPL-2.0 全文来自同作者 FerriteLib LICENSE，保作者出处；privacy-audit 同源适配，无继承历史豁免。THIRD-PARTY-NOTICES 说明外部依赖与不可再分发游戏资产。

## 保留或排除

- 旧 Source/FerriteLibUiKitDemo、DemoProbe、pack-dev、verify-fixes、Languages、旧说明/截图/fixed/dist 与 .git 历史留在旧根，只读追溯，不是本项目能力。
- 旧个人 FerriteLib.local.props 不迁入；新项目只提供可移植示例，本机路径在 ignored 设置中。
- 旧 EVIDENCE-NOTES 与历史 README 留原处；当前能力文档保必要勘误与证据限制，不移入私密任务/PM 记录、会话日志或运行原件。
- FL/US 产品及 Kernel/renderer 不迁入公开源。构建仅消费明确外部 DLL，私有本地组合包留 ignored dist。
- 游戏 DLL、字体、shader、语言资产和反编译源码不迁入。

## 旧根改动边界

迁移时 README 增加入口并完整保留原文作历史；Tools build/启动、两个 stage 脚本和客户端均只转发新实现，旧 Source、About、LoadFolders、gitignore、个人配置、Git 与 fixed 当时未改。四个已迁入的 Tools 项目旧源码经核与本根实际源码逐字节一致，已在本轮整理中移入待删除区，不再作为当前源码保留；原 demo 自身源码、历史检查、fixed、个人配置和旧包入口保持。当前新产物只放新根 dist。

## 打包输出位置合同已变更

旧 stage-tools／stage-workbench 保留参数名、含义及传入值，通过 PSBoundParameters 原样交新根实现。合法 StageDirectory 已从旧 demo/dist 改为新 ferritelib_uikit_tools/dist 下尚不存在的目录；不再兼容旧输出路径。旧路径明确报迁移原因及新根用法，不静默重写；任意根拒绝，已有 stage 不覆盖。原 demo 自身源码、旧 fixed 和旧包启动方式保持，不在旧 dist 生成新包。

从新根调用 `./scripts/stage-tools.ps1 -StageDirectory "$PWD/dist/fixed/new-name"`，或从旧 demo 根调用 `./scripts/stage-tools.ps1 -StageDirectory ../ferritelib_uikit_tools/dist/fixed/new-name`，其余原有配对参数不变；stage-workbench 使用同一输出根规则。
