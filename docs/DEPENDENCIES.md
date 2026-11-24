# 显式输入构建与包装

**开发目标为 RimWorld 1.7，跟随当前接口，不锁小构建号。** Native17 记录所选本机模块 MVID 并检查已加载模块没有混配；运行所需原游戏 GUI／字体／资源接口实际不可用时拒绝。FL API 区间、能力与同一会话身份校验保留。

## 构建四个项目

旧入口需要 pwsh 7、.NET SDK 10；Native17/Game17 另需本机当前 1.7。Node.js ≥ 20 提供并行入口：`node scripts/build-tools.mjs` 直接调用 .NET SDK，`stage-tools.mjs`／`pack-release.mjs` 读取程序集身份时使用 pwsh 7；`stage-workbench.mjs` 读取本机已有收据；三个 Node 包装入口均使用 Windows 上的 pwsh 7 执行不覆盖整树晋升。Node 入口的参数改用 `--kebab-case`，如 `--tools-profile`、`--native-output-directory`、`--window-shell`、`--coordinate-hit-test` 和 `--owner-sampling`。此次实际构建／隐藏绘制输入为 1.7.5000 rev1275，不据此推断其他未运行输入已经验证。游戏根含 Version.txt、程序集、Assets.zip、Rendering/Shaders 和官方语言资源，始终只读。

```powershell
./scripts/build-tools.ps1 -ToolsProfile Legacy08 `
  -FerriteLibNeutral '<producer-p5-native5000/neutral/FerriteLib.UiKit.dll>' `
  -FerriteLibNative '<同一 fixed/native17/FerriteLib.UiKit.dll>' -RimWorld17Dir '<游戏根>'
```

原页面基线的Current09用 `-ToolsProfile Current09`，固定输入是 `producer-current09-p2-native5000`；本轮US r6完整窗用下文显式能力／carrier-v3，不把p2当当前完整窗输入。省略 Product 保留原 All 构建。`-Product Offline` 只构建共用核心、Headless 和可选 Native17；`-Product Game17` 只需 native FL／本机游戏输入，独立构建共用核心及 Game17，不需 neutral、Headless 或 Native17 产物。

默认输出在 `dist/build/<Configuration>/<Profile>/`。`-OutputDirectory '<独立输出根>'` 同时隔离所有项目的产物与 obj（直接 MSBuild 对应 `ToolsBuildRoot`）；两个 profile 仍分开。Native17 的原 `-NativeOutputDirectory` 覆盖保留。直接 MSBuild 可复制 FerriteLib.local.props.example 为 ignored FerriteLib.local.props；脚本仍要求显式参数，不读取其他仓库的个人配置。

| profile | neutral MVID | native17 MVID |
|---|---|---|
| Legacy08 | `5bd60017-6222-4dce-b04a-8d6397dafd61` | `04617bc7-24af-4432-8d62-32f12edb1c92` |
| Current09 | `eaf0c9c4-fa54-4c67-84a6-90326cfa1178` | `daa0ee1a-1425-43b9-91d9-75f29674fb91` |

FL版本范围、能力与 StatusRevision 检查均保留；范围通过不意味着任意 DLL 可混配。LocalNativeBuild 读取 Version.txt 的 1.7 代际及四个实际模块身份，不保存永久 MVID 表。不从游戏复制任何 DLL 进构建输出。

### 显式选择通用owner数值采样 v1

在Current09构建上加`-OwnerSampling`并指定新的`-OutputDirectory`（直接MSBuild为`ToolsOwnerSampling=true`）。使用具有`UiToolConnection.OwnerSamplingVersion=1`的准确FL产物；普通Host不需要消费者provider或Tools注册。该选项与WindowShell／CoordinateHitTest独立组合，默认旧构建与Legacy08不提高载体要求。

```powershell
./scripts/build-tools.ps1 -Product Offline -ToolsProfile Current09 -OwnerSampling `
  -FerriteLibNeutral '<owner-v1>/neutral/FerriteLib.UiKit.dll' `
  -OutputDirectory "$PWD/dist/owner-v1-build"
```

Native17／Game17仍按各自原输入参数构建，不用neutral代替原生引用；未构建或运行的目标保未验。`tools/info`和包程序集身份记录`ownerSamplingVersion`。用法见[通用Host数值计时](PROTOCOL.md#通用host数值计时)。

### 显式选择窗壳 v1 构建

默认构建继续支持原 Legacy08／Current09 p2 页面入口，不新增窗壳先决条件。需要新 `UiWindowShell` 与 selection presentation 接缝时，显式使用 `-WindowShell -ToolsProfile Current09 -OutputDirectory '<独立输出根>'`，直接 MSBuild 对应 `ToolsWindowShell=true`。不要覆盖原 carrier 构建输出。

该构建只接受声明 `UiWindowShell.ContractVersion=1` 与 `SelectionOutlinePresentationVersion=1` 的配对 FL09；不靠加载多个 DLL 协商旧 carrier。最初的冻结窗壳输入是 `carrier-v1`，neutral MVID `3296291a-1928-4510-bd2d-6430b8903953`，native17 MVID `324e438b-ef3f-4213-b52f-2dcf2c012693`。两目标分别在不同进程使用，不与 p2／p5 混载；实际 producer 身份及源形仍由其交付持有。

```powershell
./scripts/build-tools.ps1 -Product Offline -WindowShell -ToolsProfile Current09 `
  -FerriteLibNeutral '<carrier-v1>/neutral/FerriteLib.UiKit.dll' `
  -FerriteLibNative '<carrier-v1>/native17/FerriteLib.UiKit.dll' `
  -RimWorld17Dir '<本机1.7游戏根>' -OutputDirectory "$PWD/dist/my-shell-build"
```

`tools/info` 和 Tools 核心程序集身份分别公开所选契约；0 表示原 page-only 构建，1 表示显式窗壳 v1 构建。旧 provider 在配对构建中仍按原注册使用。编译和组件页消费不代表正式 US 完整窗口接受。

### 显式选择原坐标命中 v1 构建

在上述独立 Current09 窗壳构建上加 `-CoordinateHitTest`（MSBuild：`ToolsCoordinateHitTest=true`），同时保 `-WindowShell`。该能力只要求新增读取的 `CoordinateHitTestVersion=1`；不提高 WindowShell／selection 版本，不把完整draw前提施加于旧读取／操作。

最初的坐标命中冻结输入是 CO 交付的 `fl09-hit-scroll-a001/carrier-v2`：neutral MVID `d5d9acb6-5389-44ac-aab7-c7d7ba06c887`，native17 MVID `67f85189-4833-4541-a6c9-180037170a82`。Offline／Game17 分别用显式输入、新 OutputDirectory，再以同 BuildDirectory 包装；`identity.json` 记录实际Tools能力与模块。两个目标、v1／v2／p2／p5不在同进程混载，不覆盖旧固定输出。

默认旧构建仍不引用新方法。D/v1产物保持旧身份，不当作v2匹配输入。v2组件证据及其输入身份保留；后续完整组合已升级为下面的v3。

### US完整窗的预算修复 v3 配对

CO交付的FL `measure-v3-20261108/carrier-v3` neutral MVID为 `5ea548d4-5a81-4650-97d5-e1225442f1b6`，native17为 `76ae2e76-4b33-406d-853e-977a7f4fd44c`；原三项契约仍为1，新增预算能力为1。Tools沿同一显式构建入口使用该配对，不把预算前提加给旧页面调用。

US r6 `scroll-fix-v3-20261108`完整provider MVID为 `db8e5a70-b391-4e61-8c77-dfc318c49fb4`，真实1.7游戏包US MVID为 `3800638c-00f3-4737-ac3b-d83149d4bae7`。完整provider已显式启用原窗壳和新布局预算；旧US开关默认false的合同由US持有。provider和游戏DLL不在同进程混载。

默认嵌入入口省略AuthorDirectory／Watch，使用模块内完整Schema2及inline Styles；此条件下作者未注册文档服务，`documents/*`明确返回无owner，不能编造事务修订。嵌入来源由实际provider模块、US资源交付及原Host definition定位。实际作者热改／Pump计量另用显式AuthorDirectory／Watch的新Host和原文件，不把两种入口冒称同一会话。

## 两种独立工具包

`stage-tools.ps1 -Product Offline` 仅包含 `headless/`、可选 `native17/` 及共用文档／源形；`-Product Game17` 仅含 `FerriteLibUiKitTools/About`、`LoadFolders.xml`、`1.7/Assemblies` 及文档／源形。游戏内包不加载脱机宿主，脱机包无需安装 mod。`-BuildDirectory` 对应构建时的 `-OutputDirectory`；省略 Product 保留原 All 包含义。

```powershell
./scripts/build-tools.ps1 -Product Game17 -ToolsProfile Current09 `
  -FerriteLibNative '<配对native DLL>' -RimWorld17Dir '<本机1.7游戏根>' `
  -OutputDirectory "$PWD/dist/my-game-build"
./scripts/stage-tools.ps1 -Product Game17 -ToolsProfile Current09 `
  -FerriteLibNative '<同一native DLL>' -BuildDirectory "$PWD/dist/my-game-build" `
  -StageDirectory "$PWD/dist/my-game-package"
```

带 Native17 的本机 fixed Offline 包可在包根导入 `UiKitTools.Client.psm1`，使用 `Start-UiKitTools -ServerDll './native17/FerriteLib.UiKit.Tools.Native17.dll'` 并显式提供外部 FL、GameRoot、隔离 StateDirectory 和 Background；不要求先生成组合工作台。Game17 构建／包检查不代表游戏内运行。


## 公开发布：构建、打包、复核

公开包装接受独立的 `--public-release` 构建根，不能从 fixed stage 或 workbench 转换。构建和输出分别选择本仓 `dist/` 下的新目录：

```text
node scripts/build-tools.mjs --public-release --product Offline --ferritelib-neutral "<fixed-neutral.dll>" --output-directory dist/public-build/offline-01
node scripts/pack-release.mjs --product Offline --build-directory dist/public-build/offline-01 --output-directory dist/release/offline-01 --version v0.1.0
node scripts/verify-release.mjs --version v0.1.0 --offline-asset dist/release/offline-01/FerriteLibUiKitTools-Offline-v0.1.0.zip --local-only
```

`Game17` 独立构建和打包：构建传 `--product Game17 --ferritelib-native "<native DLL>" --rimworld17-dir "<本机游戏根>"`，打包传相同产品并使用自己的新构建根、输出根。两包均不带 FL、游戏文件、PDB、apphost、checks 或本机收据。公开构建关闭 apphost 和调试信息，只在此模式启用显式确定性参数；普通构建不改。

打包前核收据和程序集身份，晋升前分别核成品 ZIP 与内嵌 `source-form.zip` 的确切条目；内容门扫描 PE 的 RSDS 和可打印段，也审查非 PE 文本。公开 `identity.json` 记录相对路径、版本、profile、MVID、ToolsCompatibility 和文件 SHA-256／大小，不记录本机构建路径或时间。无 Git 的源码树须为公开打包传 `--timestamp`（ISO 8601 UTC）；有 Git 时省略则取 HEAD 提交时间。此参数不属于旧本机包装前提。

本地复核可传 `--offline-asset`、`--game17-asset` 或同时传两者；去掉 `--local-only` 才使用已配置 GitHub CLI 只读复核相应 tag 的确切远端资产集合及服务端 digest。验证与打包不执行提交、打 tag 或上传。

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

构建和两个 stage 共用 `scripts/Tools.BuildSupport.psm1` 的进程失败、输出范围、不可覆盖及随包文档规则；程序集身份在短命 pwsh 7 子进程读取，不在包装会话加载／锁住构建输入。产品选择、FL 配对与两种包的内容仍由各入口负责。客户端与工作台启动器共用 `UiKitTools.Arguments.psm1`，新包及 source-form 都携带该模块；旧固定包继续使用自己的包内脚本。旧入口仍只需原环境，不新增 Node 前提；预构建的 `stage-tools.ps1` 仍支持无 Git，源形包含新引擎、入口和配置。Node 固定 stage 和 workbench 使用 Windows 同卷整树晋升，目的目录已存在即拒绝；失败候选保留在 `dist/recovery`，不删除。Node 本机 stage 用 `--build-directory`／`--stage-directory` 和可选 `--check-directory`；Node 工作台可重复传 `--evidence-file`。

作者输入兼容原 profile/assembly 的 provider-u1 结构，以及完整 C4 的 preview.profile/providers 结构；后者保两真实注册，取 provider、author、source-form 和 USE-zh，不取其旧 Tools 或 game-dev-pair。FL 输入须包含 IDENTITY.json、neutral/native17 及 source-form/LICENSE。组合包仅用于本机配对消费，包含外部 fixed 与其源形，不是获准公开发布的制品。根 workbench.json 使用包内相对路径。

```powershell
./scripts/Start-UiKitWorkbench.ps1 -PackageRoot '<新工作台根>' -Profile Legacy08 `
  -GameRoot '<准确游戏根>' -StateDirectory "$PWD/dist/runtime/session-01" -Background -Attach -Writable
```

仅完整workbench根有启动器／workbench.json和sources/；独立包不包含这些入口。旧本机 fixed 的完整 US r6 示例见 USE.md 的本机段，读取包内checks/US-r6-FL-v3.inputs.json的真实本机依赖，不含AuthorDirectory／Watch。独立source-form.zip内为同一docs/USE.md。文档修订可直接stage-tools -BuildDirectory复用既有DLL，无编译；可用原-CheckDirectory把本机示例输入记录随包放到checks/，不替代程序集身份或能力门。Game17 伴随 mod 的 About/LoadFolders 与程序集保持，但未进入真实游戏验收，不安装或替换玩家模组。

## 按受影响的宿主检查

改语义协议或页面连接时，针对受影响的 profile 使用现有 Headless 入口读取实际页面和结果；它不验证原生字体、像素或物理输入。改 Native17 的绘制或窗口路径时，在获准的隔离环境中检查对应原生入口与实际帧；改 Game17 时另核游戏宿主和生命周期。三个宿主及 Legacy08／Current09 不是可互相代签的重复烟测。

构建、打包或固定输入变化要核实际受影响的入口和配对；仅改文档或更换会话不会使未变源码及输入的有效运行证据失效。需要新包时使用新目录，不为重复启动覆盖已有 fixed。

运行 `node scripts/verify-local.mjs` 可核许可证、tracked 工作树隐私与引擎清单；显式传 `--ferritelib-neutral` 后，在两个独立新建构建根追加 Offline 本机／公开构建与各自包装。本机日志与摘要保存在 `dist/verification/`，不进入公开包。

## 隐私门的独立项目适配

新入口为 `node scripts/privacy-audit.mjs`，支持 `--candidate-list`、`--staged`、`--full-history` 和 `--pre-push`。工作树模式只扫描 tracked 文件；新增文件在进入 index 前用明确的候选清单审。获得本 clone 的 Git 配置写入授权后，可用 `node scripts/install-hooks.mjs` 安装 Node pre-push，仅设置本地 `core.hooksPath`；发现其他 hook 路径时先由维护者协调。

既有 `scripts/privacy-audit.ps1` 复用 FerriteLib 成熟脚本的文本/文件名、消息与身份、FullHistory、二进制元数据、运行时匿名五个向量；无历史债务与 placeholder 身份豁免。

- Git 建立前用 `-CandidateList '<仓外逐行相对路径清单>'` 扫全部提交候选，拒绝 dist/bin/obj/.git/local 配置。此模式只审内容，身份与历史必须提交后另审。
- 独立 index owner 暂存后用 `-Staged` 审 index 文本；要求 tracked 工作字节与 index 相同后复用元数据检查。初始提交身份仍待提交后核。
- 提交后跑 `-FullHistory`；本地发布前机械条件可用 `-FullHistory -PrePush`，不要求 remote/upstream，也不执行 push。不得以检查替代发布许可。
- 文件名检查按路径组件识别个人目录；ToolsWorkspace 是实际产品类型，不能因包含 workspace 子串而误判成本机路径。文本绝对路径检测不放宽。

图片像素／截图可见内容不属于隐私人审范围；文件、元数据、身份、历史、资源及凭据门保持。真实 PNG 的布局、字形与导出质量仍须检查。仓库未提供 CI，不宣称云端检查通过。
