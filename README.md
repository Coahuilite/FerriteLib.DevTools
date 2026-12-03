# FerriteLib.DevTools

在游戏外打开真实 UiKit 页面，读树、定位 XML，再经原控件操作并读回状态。只检查结构时，用内置组件页即可，不需要游戏或作者 provider。

## 从源码打开组件页

使用 pwsh 7 和 .NET SDK 10。把 `$neutral` 设为你自己的 **FerriteLib 0.9.x Neutral** 程序集路径；DevTools 不构建或复制它。

```powershell
$neutral = (Resolve-Path '<Neutral DLL 所在目录>/FerriteLib.UiKit.dll').Path
./scripts/build-tools.ps1 -Product Offline -FerriteLibNeutral $neutral
Import-Module ./tools/DevTools.Client.psm1
$c = Start-FerriteDevTools -ServerDll ./dist/build/Release/Current09/headless/FerriteLib.DevTools.Headless.dll `
    -FerriteLibDll $neutral -Page tools.components
try {
    (Invoke-FerriteDevTools $c tools/info).result
    (Invoke-FerriteDevTools $c workspace/read).result
} finally { Stop-FerriteDevTools $c }
```

`tools/info` 显示实际加载的 FL 版本和模块身份；`workspace/read` 返回当前页的有界结构。Headless 不测字形、像素或物理输入。已有 Offline ZIP 时可跳过构建，从[包根打开组件页](docs/USE.md#用-headless-打开组件页)。

## 选择宿主

- **Offline**：公开包提供 Headless。需要真实绘制时，另建本机 Native17，显式传入 RimWorld 1.7 与原生 FL DLL。作者页面（包括 UniversalSqueaker）通过注册参数接入。
- **Game17**：可选开发 Mod，启用后从 Mod 设置或 Ctrl+F8 打开检查器。正常游玩无需启用；工具包不含 FL 或游戏资源。

[使用与 XML 声明检查](docs/USE.md) · [构建、打包与复核](docs/DEPENDENCIES.md) · [当前能力及未验范围](docs/CAPABILITIES.md) · [协议](docs/PROTOCOL.md) · [迁移](docs/MIGRATION.md)

[架构](docs/ARCHITECTURE.md)和[规格](docs/specification.md)说明两个宿主如何共享同一套检查能力。源码采用 [MPL-2.0](LICENSE)；外部输入见[许可与来源](THIRD-PARTY-NOTICES.md)。
