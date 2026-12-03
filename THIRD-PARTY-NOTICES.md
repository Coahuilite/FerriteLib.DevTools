# 许可与依赖来源

FerriteLib.DevTools 的四个项目、XML、样式、PowerShell 客户端与脚本源自 Coahuilite 在 `ferritelib_uikit_demo` 开发的 Tools 源码。本项目采用 [Mozilla Public License 2.0](LICENSE)；源码形式再分发须保留许可通知。

`scripts/privacy-audit.ps1` 改编自同作者 FerriteLib 的 MPL-2.0 脚本；其源头为同系列的 Mwah 实现。

| 外部输入 | 来源与许可边界 |
| --- | --- |
| FerriteLib.UiKit | Coahuilite，MPL-2.0。DLL 显式提供，源码和许可由 FerriteLib 分发；DevTools 不复制 Kernel 或渲染器。 |
| UniversalSqueaker 作者 provider（可选） | 作者提供注册类型、布局、绑定和业务；遵循对应交付的许可。公开工具包不含该程序集。 |
| RimWorld、Waylith、UnityStubs、Brutal 模块、字体、shader 和语言资源 | 仅从用户合法拥有的本机游戏读取；遵循游戏及随附第三方许可。本项目 MPL 不授予再分发权。 |
| .NET SDK/runtime、PowerShell、Node.js、Git | 由使用者环境提供，不打入公开包。 |
