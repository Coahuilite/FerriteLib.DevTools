# FerriteLib.UiKit.Tools 工程规则

- 本目录是唯一活动 Tools 源根。保留四程序集及现有注册、参数和版本门；FL 是唯一 Host/Session/布局/核心 owner，US 保有业务与 Kernel 诊断。
- 修改前读相关源、调用者、文档与已有改动。只用 pwsh 7；不新增单测、case 或等价 probe/runner，可运行已有检查与实际产品路径。
- 不启动游戏、触及真实 Config/Saves、安装、占用前台或鼠标。隐藏预览须显式 Background、独立 state，并证明无激活；物理输入需要另行授权。
- 所有构建、包、本机依赖、运行证据留 ignored dist/ 或仓外；公开源不含绝对个人路径、邮箱、密钥、日志、游戏 DLL/字体/shader/反编译源码或外部私有 fixed。依赖显式传参，不隐式绑定旧 demo 源。
- 不清理历史、fixed 或他人工作。Git 写入、身份和本地提交由明确授权的唯一 index owner 负责；发布、remote/push/tag/release 独立授权。
- 发布审查复用 scripts/privacy-audit.ps1：候选文件先审，暂存后用 -Staged，提交后 -FullHistory；没有历史豁免或占位 worker 身份。原件证据与正式协作报告不进入源码。
- 当前虚拟舞台仅在 docs/VIRTUAL-STAGE.md 记录；不将未来能力写成已实现。准确 1.6、物理输入/IME 与游戏 wrapper 验收分开保持。
