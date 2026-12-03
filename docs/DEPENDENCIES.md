# 构建与包装 FerriteLib.DevTools

## 用 Neutral DLL 构建独立 Headless

从源码根用 pwsh 7、.NET SDK 10 和你选择的 **FerriteLib 0.9.x Neutral** DLL 构建。此路径不需要 Node、游戏或作者 provider。

```powershell
$neutral = (Resolve-Path '<Neutral DLL 所在目录>/FerriteLib.UiKit.dll').Path
./scripts/build-tools.ps1 -Product Offline -FerriteLibNeutral $neutral
dotnet ./dist/build/Release/Current09/headless/FerriteLib.DevTools.Headless.dll --fl $neutral --page tools.components
```

此时进程从标准输入读取 JSON-RPC，每行一条；结束输入即可退出。用 pwsh 客户端读取页面见[使用指南](USE.md#用-headless-打开组件页)。

## 按宿主选择输入

| 产品 | 输入与产物 |
| --- | --- |
| Offline | Neutral 构建 Core 和 Headless。本机还可传 `-FerriteLibNative` 与 `-RimWorld17Dir` 构建 Native17；公开包只带 Headless。 |
| Game17 | 只需 FL RimWorld17 DLL 与当前 RimWorld 1.7 安装根；独立生成 Core 和游戏开发 Mod，不构建离线入口。 |
| All（默认，本机） | 保留 Headless；显式提供原生输入时也构建 Native17 和 Game17。 |

`Current09` 是唯一 profile，要求程序集版本 `[0.9.0,0.10.0)` 及 `UiDocumentService.StatusRevision`。一个进程只加载一种目标的 FL。原生桥还核实所选游戏模块与实际加载模块一致，不用小构建号或固定 MVID 代替接口检查。游戏安装目录只读。

默认输出 `dist/build/<Configuration>/Current09/`。`-OutputDirectory` 隔离各项目的产物与 obj；`-NativeOutputDirectory` 仅覆盖 Native17 输出。直接用 MSBuild 时可从 `FerriteLib.local.props.example` 建立本机配置，脚本入口仍显式收取依赖。

### 按需启用能力

三个开关默认均关闭。打开时须选择新的 `-OutputDirectory` 和具有对应接口的 FL 0.9.x 程序集。原页面注册不新增这些依赖。

| pwsh 参数 | MSBuild 属性 | 所需 FL 能力 |
| --- | --- | --- |
| `-WindowShell` | `ToolsWindowShell=true` | `UiWindowShell.ContractVersion=1` 和 `SelectionOutlinePresentationVersion=1` |
| `-CoordinateHitTest` | `ToolsCoordinateHitTest=true` | 同时启用 WindowShell，且 `CoordinateHitTestVersion=1` |
| `-OwnerSampling` | `ToolsOwnerSampling=true` | `UiToolConnection.OwnerSamplingVersion=1`；独立于另两个开关 |

`tools/info` 与包内 `identity.json` 标识实际选择。普通构建成功不证明可选能力可用。见[协议](PROTOCOL.md#通用host数值计时)。

## 本机固定包

用同一产品和构建根包装，`StageDirectory` 必须是本仓 `dist/` 下尚不存在的目录。例如：

```powershell
./scripts/build-tools.ps1 -Product Game17 -FerriteLibNative $native -RimWorld17Dir $game -OutputDirectory "$PWD/dist/game-build"
./scripts/stage-tools.ps1 -Product Game17 -FerriteLibNative $native -BuildDirectory "$PWD/dist/game-build" -StageDirectory "$PWD/dist/game-stage"
```

`$native` 指 FL RimWorld17 DLL，`$game` 指包含 `Assembly-CSharp.dll` 的游戏安装根。包内 `FerriteLibDevTools/1.7/Assemblies/` 只放工具程序集。Offline 包带 `headless/` 和所选的 `native17/`。本机收据可含路径，`-CheckDirectory` 可加本机检查材料；两者均不作为公开分发输入。

## 公开发布：构建、打包、复核

Windows 上使用 Node.js ≥ 20、.NET SDK 10、pwsh 7。分别选择新的构建根和输出根：

```powershell
node scripts/build-tools.mjs --product Offline --public-release --ferritelib-neutral $neutral --output-directory dist/public/offline
node scripts/pack-release.mjs --product Offline --version v0.1.0 --build-directory dist/public/offline --output-directory dist/release/offline
node scripts/build-tools.mjs --product Game17 --public-release --ferritelib-native $native --rimworld17-dir $game --output-directory dist/public/game17
node scripts/pack-release.mjs --product Game17 --version v0.1.0 --build-directory dist/public/game17 --output-directory dist/release/game17
node scripts/verify-release.mjs --version v0.1.0 --local-only `
    --offline-asset dist/release/offline/FerriteLibDevTools-Offline-v0.1.0.zip `
    --game17-asset dist/release/game17/FerriteLibDevTools-Game17-v0.1.0.zip
```

公开构建不生成 apphost 或调试信息；打包核收据与程序集身份，并核成品和 `source-form.zip` 的确切条目、文本和二进制隐私。公开 `identity.json` 记录文件相对路径、版本、MVID、能力、大小和 SHA-256，不记录本机输入路径。无 Git 时显式传 `--timestamp`（UTC）；有 Git 时默认采用 HEAD 提交时间。`--local-only` 只核本机 ZIP；远端核验不等于发布许可。

## 检查对应层

`node scripts/verify-local.mjs --ferritelib-neutral <DLL>` 检查许可、tracked 隐私、冻结引擎、Offline 的本机和公开构建及对应包装。日志在 `dist/verification/`。Headless 的结构读回、Native17 的真实图形和 Game17 的游戏生命周期须分别观察。

`scripts/privacy-audit.mjs` 支持 `--candidate-list`、`--staged`、`--full-history` 和 `--pre-push`；pwsh 入口分别为 `-CandidateList`、`-Staged`、`-FullHistory`、`-PrePush`。工作树扫描只取 tracked 文件，暂存模式核 index 与工作字节，历史模式检查提交消息及身份。两条入口都不豁免历史或占位身份；出站检查不执行推送。
