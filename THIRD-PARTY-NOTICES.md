# 许可与依赖来源

## 本项目源

四项目、XML/样式、PowerShell 客户端与脚本来自同一作者 Coahuilite 的旧 ferritelib_uikit_demo 当前 Tools 实际源（含未跟踪文件），不是仅从旧 HEAD 导出。本项目采用 Mozilla Public License 2.0，全文见 LICENSE；Source Code Form 分发须保留许可通知。未引入旧 demo 实现或其探针。

`scripts/privacy-audit.ps1` 从同作者 FerriteLib 的 MPL-2.0 脚本适配；其注释记载源自同系列 Mwah 实现。保留检查向量；独立项目无历史债务豁免，无自动化占位身份。具体适配见 docs/DEPENDENCIES.md。

## 仅作为外部输入

- **FerriteLib.UiKit**：Coahuilite，MPL-2.0。使用明确配对 fixed DLL；源形及 LICENSE 由依赖提供者提供，Tools 源树不复制 FL Kernel/渲染器。许可证以所消费依赖的 LICENSE 为准。
- **US author provider**：UniversalSqueaker 作者提供的正式开发依赖；注册、布局、绑定及业务由作者持有。按其 source-form/LICENSE 与许可条件消费；Tools 源树不复制 US Kernel。独立工作台包可在私有 ignored 输出中组合作者交付，不能据此推定有公开发布许可。
- **RimWorld / Waylith / UnityStubs / Brutal 模块、字体、shader、语言资源**：来自用户合法拥有的准确本机游戏安装，仅引用或运行时读取。其许可由游戏及随附第三方声明决定；本项目 MPL 不授予这些资产再分发权，Tools 源/公开包不包含它们。
- **.NET SDK/runtime、PowerShell、Git**：由用户环境提供，不复制进源树；工具项目无新增 NuGet 包依赖。
