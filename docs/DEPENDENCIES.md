# 显式固定输入构建与包装

## 构建四个项目

需要 pwsh 7、.NET SDK 10；Native17/Game17 另需准确本机 1.7.5000 rev1275。游戏根含 Version.txt、程序集、Assets.zip、Rendering/Shaders 和官方语言资源，始终只读。

```powershell
./scripts/build-tools.ps1 -ToolsProfile Legacy08 `
  -FerriteLibNeutral '<producer-p5-native5000/neutral/FerriteLib.UiKit.dll>' `
  -FerriteLibNative '<同一 fixed/native17/FerriteLib.UiKit.dll>' -RimWorld17Dir '<游戏根>'
```

Current09 用 `-ToolsProfile Current09`，固定输入换成 `producer-current09-p2-native5000`。四项目输出在 `dist/build/<Configuration>/<Profile>/`。两个 profile 的 obj 分开；Native17 的 `-NativeOutputDirectory` 原可选覆盖保留。直接 MSBuild 可复制 FerriteLib.local.props.example 为 ignored FerriteLib.local.props；脚本仍要求显式参数，不读取其他仓库的个人配置。

| profile | neutral MVID | native17 MVID |
|---|---|---|
| Legacy08 | `5bd60017-6222-4dce-b04a-8d6397dafd61` | `04617bc7-24af-4432-8d62-32f12edb1c92` |
| Current09 | `eaf0c9c4-fa54-4c67-84a6-90326cfa1178` | `daa0ee1a-1425-43b9-91d9-75f29674fb91` |

版本范围、能力与 StatusRevision 检查均保留；范围通过不意味着任意 DLL 可混配。准确游戏门在 LocalNativeBuild.cs，检查 Version.txt 与四个程序集 MVID；不从游戏复制任何 DLL 进构建输出。

## 先固定 Tools，再组合本地工作台

```powershell
./scripts/stage-tools.ps1 -StageDirectory "$PWD/dist/fixed/legacy-01" -ToolsProfile Legacy08 `
  -FerriteLibNeutral '<Legacy08 neutral DLL>' -FerriteLibNative '<配对 native DLL>'
# 对 Current09 同样固定到另一个新目录，再组合：
./scripts/stage-workbench.ps1 -StageDirectory "$PWD/dist/workbench/local-01" `
  -LegacyToolsRoot '<legacy-01>' -CurrentToolsRoot '<current-01>' `
  -LegacyFlRoot '<Legacy08 fixed根>' -CurrentFlRoot '<Current09 fixed根>' `
  -AuthorProviderRoot '<作者正式 fixed根>' `
  -AuthorRegistrationType '<完整注册类型>' -AuthorPreviewId '<作者页面ID>'
```

StageDirectory 必须是本项目 dist 下尚不存在的目录，固定输出不覆盖。旧 demo 两个 stage 入口仅原样转发参数，旧 demo/dist 输出路径已不兼容并明确拒绝；不会静默重定位或放宽为任意目录。Tools stage 只复制 Tools 文件名白名单；source-form.zip 只含公开源、文档及许可，不依赖 Git 已初始化。identity 是 ignored 本机输入记录，可含绝对路径，不用于公开源分发。

作者输入兼容原 profile/assembly 的 provider-u1 结构，以及完整 C4 的 preview.profile/providers 结构；后者保两真实注册，取 provider、author、source-form 和 USE-zh，不取其旧 Tools 或 game-dev-pair。FL 输入须包含 IDENTITY.json、neutral/native17 及 source-form/LICENSE。组合包仅用于本机配对消费，包含外部 fixed 与其源形，不是获准公开发布的制品。根 workbench.json 使用包内相对路径。

```powershell
./scripts/Start-UiKitWorkbench.ps1 -PackageRoot '<新工作台根>' -Profile Legacy08 `
  -GameRoot '<准确游戏根>' -StateDirectory "$PWD/dist/runtime/session-01" -Background -Attach -Writable
```

完整交互见 USE.md。Game17 伴随 mod 的 About/LoadFolders 与程序集保持，但未进入真实游戏验收，不安装或替换玩家模组。

## 隐私门的独立项目适配

scripts/privacy-audit.ps1 复用 FerriteLib 成熟脚本的文本/文件名、消息与身份、FullHistory、二进制元数据、运行时匿名五个向量；无历史债务与 placeholder 身份豁免。

- Git 建立前用 `-CandidateList '<仓外逐行相对路径清单>'` 扫全部提交候选，拒绝 dist/bin/obj/.git/local 配置。此模式只审内容，身份与历史必须提交后另审。
- 独立 index owner 暂存后用 `-Staged` 审 index 文本；要求 tracked 工作字节与 index 相同后复用元数据检查。初始提交身份仍待提交后核。
- 提交后跑 `-FullHistory`；本地发布前机械条件可用 `-FullHistory -PrePush`，不要求 remote/upstream，也不执行 push。不得以检查替代发布许可。
- 文件名检查按路径组件识别个人目录；ToolsWorkspace 是实际产品类型，不能因包含 workspace 子串而误判成本机路径。文本绝对路径检测不放宽。

该门不验证游戏资产授权、PNG 视觉内容或运行行为；人工审查候选、依赖来源与真实 PNG 仍各有用途。仓库未提供 CI，不宣称云端检查通过。
