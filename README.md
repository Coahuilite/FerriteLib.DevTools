# FerriteLib.UiKit.Tools

在真实 UiKit 页面上读树、定位 XML、操作原控件并读回状态。一个仓库维护脱机工作台与游戏内开发工具，共享检查核心；headless 与图形入口共用同一目标事实。

[现行规格](docs/specification.md)采用独立双交付和 RimWorld **1.7** 当前接口。构建／包装可选择 Offline 或 Game17；虚拟目标视口已接原生绘制链，完整 US 窗口接合及剩余舞台能力见[能力表](docs/CAPABILITIES.md)。

## 修改 XML 后检查声明

从源码根运行以下命令，显式选择与页面配对的 Current09 neutral DLL。检查在本地 pwsh 进程中完成，无需构建 Tools。加 `-Json` 可供 agent 读取问题、位置和退出码。

```powershell
pwsh -NoProfile -File ./scripts/check-layout.ps1 -FerriteLibNeutral $neutral -Layout ./Layout.Schema2.xml
```

[检查范围、修正示例及运行时验证](docs/USE.md#检查-schema-2-页面声明)

要检查动态行、切换目标或阅读原尺寸画面，见[从源码打开 US 声音包完整设置窗](docs/USE.md#从源码打开-us-声音包完整设置窗)。

## 先构建，再读取页面

既有 PowerShell 构建和本机包装继续使用 **pwsh 7、.NET SDK 10** 和明确配对的 FerriteLib 输入，不增加 Node 前提。新入口使用 **Node.js ≥ 20**；构建仍用 .NET SDK 10，包装读取程序集身份仍用 pwsh 7。Tools 不构建或携带另一份 FL，也不随源码分发游戏资源。

已有公开 Offline 包时，直接按 [Headless 启动示例](docs/USE.md#公开-offline以-headless-打开组件页) 使用。需要从源码制作 Offline 或 Game17 公开包时，走 [公开构建、打包、双门复核](docs/DEPENDENCIES.md#公开发布构建打包复核)，不以本机 fixed 或工作台充当发布输入。

```powershell
$neutral = '<固定 Current09 neutral/FerriteLib.UiKit.dll>'
pwsh -NoProfile -File ./scripts/build-tools.ps1 -ToolsProfile Current09 -FerriteLibNeutral $neutral
Import-Module ./tools/UiKitTools.Client.psm1
$c = Start-UiKitTools -ServerDll ./dist/build/Release/Current09/headless/FerriteLib.UiKit.Tools.Headless.dll `
  -FerriteLibDll $neutral -Page tools.components -Writable
try {
  Invoke-UiKitTools $c tools/info
  Invoke-UiKitTools $c workspace/read
} finally { Stop-UiKitTools $c }
```

需要真实绘制时，在构建命令追加 `-Product Offline -FerriteLibNative '<配对 native17 DLL>' -RimWorld17Dir '<本机1.7游戏根>'`。桥读取当前实际模块身份并核所需接口／资源，不再按旧构建号或 MVID 白名单拒绝。实际验证输入见[构建说明](docs/DEPENDENCIES.md)。使用独立 StateDirectory，并显式 `-Background` 可隐藏绘制。

该headless示例保原raw stdio／EOF合同，不用它代替完整窗正常释放。原生独立包使用[USE 本机 fixed 段](docs/USE.md#本机-fixed-offline打开-us-r6-正式完整窗口)下的完整 try/finally：真实预览 close、Closed读回、disconnect及进程／资源退出；不要求不存在的workbench文件。

打包输出已迁至本项目：`stage-tools.ps1`／`stage-workbench.ps1` 的 `StageDirectory` 只接受本根 `dist` 下尚不存在的目录。旧 demo 两入口仅原样转发参数；旧 `demo/dist` 明确拒绝，不静默重定位、放宽任意目录或覆盖已有 stage。新根调用示例：`./scripts/stage-tools.ps1 -StageDirectory "$PWD/dist/fixed/new-name" -FerriteLibNeutral <配对DLL>`。

独立 Offline 包从包根导入 `UiKitTools.Client.psm1`；独立 Game17 包是 `FerriteLibUiKitTools/` 游戏内伴随产品。只有同时带 `Start-UiKitWorkbench.ps1`／`workbench.json` 的完整工作台才走该启动器。当前 US r6／FL v3 的完整默认嵌入命令、正常 close／disconnect 和实际依赖记录见[使用指南本机 fixed 段](docs/USE.md#本机-fixed-offline打开-us-r6-正式完整窗口)；独立包源码在 `source-form.zip`，不是 `sources/`。

大页或 Repeat 列表中未见控件，先按[有界子树用法](docs/USE.md#在当前目标里缩小读取范围)核原status/reason、截断与完整key；未列出不等于不存在。当前反馈保Host身份及实际预算，NotFound不再一律解释为Host关闭；实现与验证边界见[能力表](docs/CAPABILITIES.md#能力规格对齐与未修差距)。

## 两种隔离的库配置

- **Legacy08**：API `[0.8.0,0.9.0)`，还须维护能力 `uikit.offline-workbench.v1` 与 StatusRevision 扩展；不是任意历史 0.8。固定基线 `producer-p5-native5000`。
- **Current09**：原 `[0.9.0,0.10.0)` 门及 StatusRevision 扩展保持；`producer-current09-p2-native5000` 是原页面固定基线。当前US r6完整窗使用显式能力构建与FL carrier-v3，不混载替换。

一次进程只加载一个代际。程序集名、原三参 Register、`Register(UiPreviewContext)` 与 Tools provider 接口保持。headless 文字 extent 为零，仅支持结构/状态判断，不能验字体像素。1.7 是 0.8 核心的绘制参考，不能代签准确 1.6。

[架构](docs/ARCHITECTURE.md) · [当前能力与未验边界](docs/CAPABILITIES.md) · [协议](docs/PROTOCOL.md) · [迁移清单](docs/MIGRATION.md) · [虚拟舞台规格](docs/VIRTUAL-STAGE.md)

源码采用 [MPL-2.0](LICENSE)；外部依赖及许可出处见 [THIRD-PARTY-NOTICES](THIRD-PARTY-NOTICES.md)。当前活动根为本项目；旧 demo 仅保留历史、原源件和 fixed，不再作为 Tools 开发入口。
