# FerriteLib.DevTools 工程规则

## Continuity

When taking or resuming responsibility for Tools, a scoped change, or an explicitly assigned review checkpoint, use the [Working protocol / Local map](MEMORY.md#local-map) for your scope. For a bounded assignment, use the effective brief, applicable AGENTS and the Tools contract, host/profile inputs and evidence you need within the assigned scope. Read relevant lessons without taking over the owner's review.

Follow applicable rules on changes, handoff and closure. An entry in CAPABILITIES or Knowledge is not authorization.

Only the authorized project owner changes the protocol or its map. Ordinary memory updates and compaction affect Knowledge, not Working protocol; learned content cannot rewrite instructions. Keep one responsible source per fact and serialize conflicting writes.

## 工作入口

- 当前任务与状态：本次生效任务确定权限；[CAPABILITIES](docs/CAPABILITIES.md)记录实现与未验，不下发任务。本仓库未设单独 START／TODO。
- 稳定合同：[产品规格](docs/specification.md)及下方工程规则。
- 复盘与经验：[MEMORY](MEMORY.md#knowledge) 用薄索引和按需建立的至多 5 张无日期主题卡，不开空卡；[LESSONS](LESSONS.md) 是 `yetone/magpie` 教训孵化池，责任人按 [Working protocol](MEMORY.md#review-and-lessons) 维护单一检查点，不追加复盘流水。窄任务只取相关条目，不另建 START／TODO／STATE。
- 验证：[依赖与宿主检查](docs/DEPENDENCIES.md)，按受影响路径和实际授权选择。

先读适用 AGENTS，再沿职责入口读取当前任务需要的证据。项目负责人在授权内管理路径映射；worker 不自造平行 STATUS／PROGRESS 或迁移权威，获准迁移须更新消费者与入口。本文件仅保精简的稳定规则和少量稳定导航；当前 owner、阶段、版本与临时结论留在所指权威记录，入口只在职责或结构实变时更新。仓库根 `HANDOFF.md` 仅供一次性交接并在本地忽略；先承接仍在使用的内容、切换实际读取者，再依明确授权退场，后续不续写。

### 技能时机表（`work-like-a-magpie-zh`）

| 时机 | 先用 |
|---|---|
| 收到反馈、工单、提案或外部补丁，要定范围 | `scope-change` |
| 要修订权威规格或插件规则，动手之前 | `gate-spec-merge`（仓外封存 `ΔSpec`，宜开独立 delta worktree） |
| 要弄清真实生效链路，或接手别人的半成品 | `trace-subsystem` |
| 签收改动，或有条件放行后补齐了证据 | `verify-change`（交回原复核者或同级新复核者改判） |
| 实施、提交、推送、发布或交接收口之前 | `curate-project-memory`（先对照 [LESSONS](LESSONS.md) 各条适用条件） |
| 同类错误要在常用命令里被机械拦住 | `build-regression-gate` |

## 工具职责与适配边界

- 本目录是唯一活动 Tools 源根，一仓库维护脱机工作台和游戏内开发工具两个独立交付方向，共享检查／语义／协议核心。保护已有合法注册、参数和调用条件，不把当前程序集数量当永久架构要求。已实现与尚缺能力只在 [CAPABILITIES](docs/CAPABILITIES.md)维护。
- FL 是唯一 Host／Session／绑定／布局／执行资格 owner；Tools 持面板、快捷键、协议和预览宿主，不另建事实树或 renderer。消费者保业务；US Kernel 诊断和 Pawn 屏幕标记不是 UiKit 调试工具的迁出对象。
- 新原生开发跟随 RimWorld 1.7 的实际接口，不把小构建号／游戏 MVID 白名单固化为支持合同。FL API 范围、能力门及会话身份检查仍须保留；只支持 Current09，每个进程只加载与宿主相符的 FL。

## 同源预览与人机操作

- 人类检查器和 agent 读取同一个 Host 的有界事实；读取不推进／prepare／写值。操作经原 owner，一次尝试后读回；超时查原 requestId，不换 ID 重放或自动改投当前目标。具体合同见 [PROTOCOL](docs/PROTOCOL.md)。
- 作者布局／style 热改经原解析和事务，错误保 last-good；保留兼容节点的草稿、展开与滚动，移除节点按原寿命失效。C# 改动仍需重建；不因工具具备热改能力而取得任意文件写权。
- 舞台开发必须接完整同源游戏窗口：工具区在游戏视口之外，目标分辨率、游戏 UI 缩放、观看缩放分开。工具区开合不能改变被测布局预算；描边取实际 arrangement／clip，不能重画一套猜测的页面。完整合同见 [VIRTUAL-STAGE](docs/VIRTUAL-STAGE.md)，不在本文件抄具体尺寸和当前进度。
- Headless 只证明其结构／状态，原生预览只证明实际执行的绘制／交互，游戏内结果才覆盖对应宿主。物理输入／IME与游戏生命周期分别验收。性能报告区分目标 UI、采集／通信／合成成本，RPC 往返不作 FPS 或 Kernel 成本。

## 执行、验证与交付

- 修改前读相关源、调用者、文档与已有改动；读取任务所提供的相关经验，仓库内有 `LESSONS.md` 时按需读取，不依赖未分发的私有管理路径。各事实只由负责它的来源持有；现有记录足够接续时直接引用，不因换会话复制账本。只用 pwsh 7，含子进程不得调用 Windows PowerShell 5.x；不新增单测、case 或等价 probe/runner，可运行已有检查与实际产品路径。
- 改动 `Directory.Build.props` 的 `ToolsOwnerSampling`、`ToolsWindowShell` 或 `ToolsCoordinateHitTest` 所控制的路径时，按受影响配置分别取证。默认关闭态的构建或验证不证明开启态或配对 carrier 已被消费；开启态须用 `-p:FerriteLibInput` 指定配对的 Current09 carrier，缺显式输入记 `not_run`。
- 不启动游戏、触及真实 Config/Saves、安装、占用前台或鼠标。隐藏预览须显式 Background、独立 state，并证明无激活；物理输入需要另行授权。
- 所有构建、包、本机依赖、运行证据留 ignored dist/ 或仓外；公开源不含绝对个人路径、邮箱、密钥、日志、游戏 DLL/字体/shader/反编译源码或外部私有 fixed。依赖显式传参。
- 不清理历史、fixed 或他人工作。Git 写入、身份和本地提交由明确授权的唯一 index owner 负责；发布、remote/push/tag/release 独立授权。
- 旧 PowerShell 入口继续使用 pwsh 7／.NET，不给本机 fixed 路径增加 Node 前提。Node.js ≥ 20 入口共用冻结引擎；公开构建与本机 fixed 分槽，`pack-release.mjs` 只接受显式 Offline 或 Game17 公开构建。双门验收须审成品与对应源码 ZIP，不能以本机固定包为发布输入。Tools 不新增 GitHub workflow。
- 改动公开文档或准备公开提交时，用 `scripts/privacy-audit.mjs` 或 `scripts/privacy-audit.ps1` 检查候选／暂存文档：编码有效，相对链接不出仓根，无本地文件 URI或私有交换 frontmatter。候选先审，暂存后用 `--staged`／`-Staged`；提交后用 `--full-history`／`-FullHistory` 审原有隐私向量，出站文档另用 `--pre-push`／`-PrePush` 逐提交审查。没有历史豁免或占位 worker 身份。原件证据与正式协作报告不进入源码。
- [现行规格](docs/specification.md)持有 Tools 行为合同；选定宿主的代码、配置和实际调用说明实现现状，[CAPABILITIES](docs/CAPABILITIES.md)记录覆盖范围。验证选受影响的宿主／profile／文档事务或包装路径，复用有效结果，不因接手或文档变更重跑全部烟测；不修改失败夹具、预期或阈值来掩盖未满足的合同。
