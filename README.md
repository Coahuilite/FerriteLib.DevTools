# FerriteLib.UiKit.Tools

在真实 UiKit 页面上读树、定位 XML、操作原控件并读回状态。一个仓库维护脱机工作台与游戏内开发工具，共享检查核心；headless 与图形入口共用同一目标事实。

[现行规格](docs/specification.md)已采用独立双交付、虚拟游戏舞台及跟随 RimWorld **1.7** 的方向；完整独立分包与舞台尚待实现，当前入口及版本门限制见下文。

## 先构建，再读取页面

需要已有 **pwsh 7、.NET SDK 10** 和明确配对的 FerriteLib 输入。Tools 不构建或携带另一份 FL，也不随源码分发游戏资源。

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

需要真实绘制时，在构建命令追加 `-FerriteLibNative '<配对 native17 DLL>' -RimWorld17Dir '<准确游戏根>'`。新开发以 **RimWorld 1.7** 为目标、不锁小构建号；当前已交付 Native17 仍有旧精确版本／模块白名单，需在后续实现中改为实际接口与资源能力判断。当前包的可用输入见[构建说明](docs/DEPENDENCIES.md)。使用独立 StateDirectory，并显式 `-Background` 可隐藏绘制。

```powershell
$c = Start-UiKitTools -ServerDll ./dist/build/Release/Current09/native17/FerriteLib.UiKit.Tools.Native17.dll `
  -FerriteLibDll '<配对 native17 DLL>' -GameRoot '<准确游戏根>' `
  -StateDirectory "$PWD/dist/runtime/my-session" -Background -Writable
try { Invoke-UiKitTools $c viewport/read } finally { Stop-UiKitTools $c }
```

打包输出已迁至本项目：`stage-tools.ps1`／`stage-workbench.ps1` 的 `StageDirectory` 只接受本根 `dist` 下尚不存在的目录。旧 demo 两入口仅原样转发参数；旧 `demo/dist` 明确拒绝，不静默重定位、放宽任意目录或覆盖已有 stage。新根调用示例：`./scripts/stage-tools.ps1 -StageDirectory "$PWD/dist/fixed/new-name" -FerriteLibNeutral <配对DLL>`。

完整包从包根的 `Start-UiKitWorkbench.ps1` 启动；构建、包装和配对合同见[依赖与包装](docs/DEPENDENCIES.md)，交互与 agent attach 见[使用指南](docs/USE.md)。

## 两种隔离的库配置

- **Legacy08**：API `[0.8.0,0.9.0)`，还须维护能力 `uikit.offline-workbench.v1` 与 StatusRevision 扩展；不是任意历史 0.8。固定基线 `producer-p5-native5000`。
- **Current09**：原 `[0.9.0,0.10.0)` 门及 StatusRevision 扩展保持；固定基线 `producer-current09-p2-native5000`。

一次进程只加载一个代际。程序集名、原三参 Register、`Register(UiPreviewContext)` 与 Tools provider 接口保持。headless 文字 extent 为零，仅支持结构/状态判断，不能验字体像素。1.7 是 0.8 核心的绘制参考，不能代签准确 1.6。

[架构](docs/ARCHITECTURE.md) · [当前能力与未验边界](docs/CAPABILITIES.md) · [协议](docs/PROTOCOL.md) · [迁移清单](docs/MIGRATION.md) · [虚拟舞台规格（待实现）](docs/VIRTUAL-STAGE.md)

源码采用 [MPL-2.0](LICENSE)；外部依赖及许可出处见 [THIRD-PARTY-NOTICES](THIRD-PARTY-NOTICES.md)。当前活动根为本项目；旧 demo 仅保留历史、原源件和 fixed，不再作为 Tools 开发入口。
