# 当前能力与未验边界

## Native17 脱机输入帧（2026-11-25）

1.7.5014 rev1195 的 Waylith 实际窗口事件可能先于 Tools 的 PrePollEvents 回调到达。Native17 在原 IMGUI 输入分发及主线程绘制完成后清理已消费的设备边沿；没有第二重事件消费、焦点门或全局输入。释放后若真实输入桥停靠鼠标位置，仅在原输入分发期间从本帧实际按钮状态事件取得位置，Repaint／普通移动仍用原设备坐标。旧无 Waylith.Windowing 入口与 Game17 游戏内输入生命周期不改。

使用配对 Tools 48bea2b 后续修复／FL 96c93d7／US 91cca5e 的未插桩 Native17 产品候选，在独立非输入桌面上实测：Human 的 us.core/Select 条目单次 Esc 关闭而仍保 Human 表；作者按钮展开、从候选中选择 AuthorA、清除返回全部，Human 关与 Sanguophage 开保持。各步多帧回读及其后的语义导航均正常。实际原件与构建限制见本机 ignored dist/prerelease-native-input/RESULT.md。该证据限已执行的离线按键/点击与原语义路径；不代签物理设备、IME、滚轮、Game17 或真实游戏。

## 布局声明静态检查

[源码 CLI](USE.md#检查-schema-2-页面声明) 已在 Current09 API 0.9.0 中立程序集、US 实际设置页面和开发候选上运行。开发候选读取了 119 个容器，零诊断。受控副本在 Repeat 模板容器加入 FL 现有回归用例的未知属性后定位到模板路径，去掉后通过；拼错模板引用报告结构错误，拼错样式 token 报告声明丢弃。Legacy08 返回不支持。该入口检查声明，交互按对应 Host 的操作与回读验收。

## 能力规格对齐与未修差距

2026-11-08能力规格分析已采用；2026-11-09已按可靠性WO实现Tools T1-A反馈与T1-B独立清理，并构建两profile的Offline入口。CO放行的FL08/09 R1准确工件已由匹配真实caller消费：09原Raven slice-001失败路径取得after-success，08原US B provider完成一次操作和实际值读回。FL整体R1与产品接受仍归CO／PM。既有舞台成果仍见下文；其余已采用目标沿[开发计划](EXPANSION-PLAN.md)，不另建Tools TODO。

| 类别／状态 | 当前事实与来源 | 差距及下一步 |
| --- | --- | --- |
| TOOL-03既有有界读取：已实现，补清用法 | `ToolsApplication.Budget`、`ToolsWorkspace.Read/ReadingSummary`；`hosts/read`／`targets/capture`支持预算和真实子树，默认128，workspace/read固定128，已有truncated提示 | 用[协议](PROTOCOL.md#有界子树截断与缺席)和[用法](USE.md#在当前目标里缩小读取范围)区分输出截断与节点存在；不是新增无限读取或页面容量 |
| TOOL-03状态分类：**T1-A已实现** | `ReadingFeedback/ShowReading`保Host、原status/reason及查询预算；只按`no-live-host-with-identity`解释Host缺席，不推测其他NotFound的隐藏／移除原因。未连接入口明确`-32006`；构建能力与当前宿主／Host条件分别投影 | 组件与准确R1真实caller的Capture→Queue→同ID Result→实际值读回、Native渲染及正常退出已运行；存活Host的缺席子树与异常分支仍只有静态证据 |
| FL双线R1：**CO准确工件已实际消费** | 09同一slice-001 provider／原宽通知：旧死亡0.8后121个Stale／targets0；新R1同路径121节点Sampled／targets30，后续原发狂0.9请求可处理并读回预算值。08匹配Legacy08 US B provider实际读回null→Disabled | 原FL owner负责修复及完整R1接受材料，CO／PM核收。本次after仍不证明旧进程唯一pending键；宽松／重复NotifyChanged不是旧API违约；不借005/006成功替代原路径 |
| 消费者与挑战证据：分版本复用 | scene-002仍全量通知而已执行路径成功；003为静态候选；005/006后续成功改变通知/定义/来源等条件 | 拒绝“全量必败”“005/006已修核心”“旧121失败由128导致”。部分Repeat／隐藏失败缺当时完整capture，不写成128唯一原因；Item参数与作者文档owner接线归调用者 |
| 坐标与读／操作：已有入口，未验层不扩签 | `VirtualStage.QueryPoint`一次观看反算、`ToolsWorkspace.Hit`交原FL；`ToolsApplication`和原连接Capture／Queue／Result；几何来源及pass分开 | page-local arrangement不是HostWindow点；frame／layout stamp不是逐键commit。命中不执行，操作仍核原opaque地址。物理键鼠/wheel/IME、Game17等保下文未验 |
| TOOL-06退出：**T1-B已实现，异常分支静态** | `Close/Dispose`、provider／workspace／内置页面、Native preview／bridge及pipe按owner隔离独立清理；注销与cleanupCompleted分开，最近16份同Host关闭结果保原始和后续原因 | 正常Native关闭、pipe detach保Host和产品exit0已运行；异常Dispose未注入／未运行，不称所有资源失败场景实测通过。借用方不Dispose借用资源，失败不重试非幂等释放 |
| 已采用但未实施的能力方向 | FL可靠性优先、输入取消随切片、显式新双轴Scroll、有限画布、inline详情；完整焦点／模态／原生可访问桥为后续ADDED | 具体归属、进入／完成／退出及不做见[计划](EXPANSION-PLAN.md#已采用目标与交付顺序)。shader、研究业务、游戏Def/InfoCard不迁入Tools；新能力不反写旧入口条件 |

FL09实际语义已接合到下列文档与change定位；该表保合同定位职责，准确R1消费见下节。已有API／能力门与1.7当前接口、Neutral／平台界限不变；T1源码与本轮新本机构建没有进入r15旧冻结包／source-form。

### P0 owner计量：FL通用入口与Tools接合，原生待验

前一安全子集已修改既有采集／结果路径：`DocumentCallMeasurement`使用ticks累积与值key，读取固定不可变统计投影，stop冻结待Repaint关联；`ToolsWorkspace.Sampling`保留原32-pass／4-report、armed／Partial／deadline／eviction语义，将逐pass和完成时JSON序列化移至显式报告读取／导出，并缓存投影后释放原报告图。`cost/read/request`仍为作者provider投影／原请求ledger，不改为Tools sampler；静默路径不启动新仪器。

上段安全子集的构建与Headless原件保在本机ignored `dist/p0-owner-measurement-20261114/`及同级构建日志，不替代新配对。文档计量的原生stop／Repaint尚未运行。

PM已采用FL公共Host通用opt-in仪器：FL每Host持有有界标量采集，兼容公共Window／Shell／Host路径无需消费者provider。Tools 的 `-OwnerSampling` 开启 `ToolsOwnerSampling=true`，须以 `-p:FerriteLibInput` 指定配对的 Current09 carrier（OwnerSamplingVersion=1）；默认关闭态不证明此配置或其消费。开启后经同一Host连接、queue／ledger请求、读取并导出`UiOwnerStatsSnapshot`；原cost provider不改。工作区“Host数值计时”按钮与`timing/*`共用入口，默认不每帧刷新；导出只取最后显式读取。`targetKind`区分Tools-owned preview与外连Host。源码／指标合同由配对FL的DEV-10及连接指南持有，Tools用法见[协议](PROTOCOL.md#通用host数值计时)。

本轮新配对、准确基线SHA／dirty范围、工件SHA-256／MVID及实际Headless产品原件在ignored `dist/p0-fltools-20261114-02/`；FL输入与普通构建／既有检查原件在其`dist/p0-owner-20261114/`。已取得通用NotSampled→Armed（请求当轮不拼尾段）→Complete、Partial／missing、同ID不重启、冻结读回及关闭后的原代际结果；对象明确是Tools自有组件preview，不是US或第二真实消费者。原cost读取仍Unsupported。

**未验：**真正US warm expand／静止Draw、原生关闭／armed／report A/B、UI像素／输入和完整采集扰动。FL记录原生窗口入口（含BeforeDraw）、Pump、准备、同步、布局／预算、Draw内同步API提交；FL外侧、独立／延后提交、线程CPU、GPU／present仍unknown，不以inclusive父子相加或旧r4/r5数据补层。本轮未启动任何真实窗口。1.7普通编译尚需授权范围内原始引用输入，Native17／Game17新配对构建及真实运行不由Neutral／1.6证据代签。

### T1实现与准确R1消费

DSP-RELIABILITY-TOOLS-A001 r1的当前实现及消费证据由`RPT-RELIABILITY-TOOLS-A001` r2交CO；r1保独立实现完成、待工件的partial时点。本机原件位于该派发指定的`tools-a001`临时证据根，不进入公开源或旧包。独立阶段用p5/v3；CO的`reliability-r1-pair-r1`放行后，以两线`fl-a001-r1`准确Neutral／RimWorld17输入各构建新的Release Offline输出，零警告／错误，不覆盖旧包。

实际Native17载入FL09 MVID `54659e82-7b01-4e3b-b338-9b40a95a11a2`、FL08 `818e0df5-0467-48d1-883c-957dba84545b`。09沿未改的`Run-RavenProbabilityTimeline.ps1`消费冻结slice-001 provider（MVID `9c47da59-e64d-43d3-ae58-f87c943e24c6`）；原全量通知未过滤，同Host4／definition0完成死亡0.8、发狂0.9请求、Home／Base、拟声关开。九份实际时点均Sampled、几何Stale为0；死亡后仍121节点／30能力，发狂实际值为0.19999999、成功0%。08沿原US B u3/C4 provider（MVID `d0fae9fc-7754-4f77-974a-12f0f3a31334`）的当前Repeat完整key和opaque能力选择“关闭”，同mount35由typed null读回Disabled，未写真实配置。

实际组件caller通过当前不透明能力执行一次Activate，Queued／attempted=false→同requestId Handled／attempted=true→model activations 0→1；Headless由显式owner/advance，Native17由原回调执行。Native检查器实际PNG已查看，原geometry来源与Host-window空间可读，完整操作反馈不再藏在作者来源折叠内。正常关闭结果为unregistered／cleanupCompleted，所选Host保留；pipe detach后Host仍活、连接Disconnected，随后正常产品退出。Background实测visible=false／focused=false，descriptor终态closed。

准确R1两次Native运行均显式Background／独立state，visible=false／focused=false，正常close的cleanupCompleted=true，exit0及descriptor closed。09原死亡80%／后续预算PNG、08实际“关闭”PNG已查看；不新增截图渠道。Neutral是准确构建输入，未把它记作本次真实caller的runtime载入。异常清理、存活Host缺席子树的分类、timeout不取消以及未知结果不重播仍按源码／原合同核对，没有新增故障case／probe或故障注入。Game17、真实1.6、物理输入／IME与游戏生命周期保持原未验层。

### FL09 合同与来源定位

以下路径相对**配对FL源码／文档包根**；不是Tools内的同名文件，也不要求相邻checkout或私有交接目录作为使用依赖。现行总入口为`docs/specification.md`，签名／用法为`docs/development/0.9/tools.md`。语义按2026-11-08的0.9开发文档接合；API0.9.0、范围`[0.9.0,0.10.0)`，工具/预览面仍为public-unstable。shell contract、selection presentation、coordinate hit、budget measurement为各自已存在的v1；API号本身不保证任意DLL含全部接缝，新双轴/画布无已实现版本号。

现行正文根为`docs/openspec/specs/`：

| 消费的接口语义 | FL现行正文（相对正文根） | 源码／目标状态的权威定位 |
| --- | --- | --- |
| FQ1普通通知/收敛 | `core/binding-reactivity/spec.md` ORDINARY/U2/U5；`core/layout/spec.md` RU2-B/E；`core/observation/spec.md` R9-FACTS | `docs/openspec/implementation.md#fl09-reliability`：R1生产实现及全合同证据由FL持有，Tools准确消费见上节；不加当前可见/真实变值过滤门 |
| FQ2隐显/退休/缺席 | `core/lifetime-recovery/spec.md` END/H1/H2；`contracts/definition-update/spec.md` PREPARE/STAGE/SEAL；`contracts/developer-tools/spec.md` DEV-02/08 | `docs/openspec/implementation.md#fl09-tools-semantics`：retained可读稿但geometry/value未采样；未知子树NotFound不等于Host关闭；真退休新mount不继承旧UI |
| FQ3坐标/命中 | `core/observation/spec.md` R9-FACTS；`contracts/developer-tools/spec.md` DEV-02/05/06 | 同一实现账FQ3及连接指南“Inspect the original pointer owner at a coordinate”：page-local与Host-window分开，原draw selection/point事实可用；非任意矩形转换服务 |
| FQ4预算/地址寿命 | `core/observation/spec.md` R9-STATUS/DISCOVERY；`contracts/developer-tools/spec.md` DEV-02/04 | 同一实现账FQ4：FL R9默认64/8/512/32不同于Tools默认128政策；Capture换未排队地址，pending保原能力再重核；MeasureBudget仅约束其新用法 |
| FQ5新双轴/有限画布/后续输入 | 新保证不在现行正文，见下列已采用change | `docs/openspec/changes/fl09-basic-ui-capabilities/proposal.md`及其ADDED规格：已采用、未实施，无新签名/XML词汇/能力版本 |
| FQ6关闭/借用/失败 | `core/lifetime-recovery/spec.md` END/RELEASE；`contracts/definition-update/spec.md` STAGE/SEAL；`contracts/developer-tools/spec.md` DEV-01/03/05/06 | 同一实现账FQ6：detach/Host/preview各守寿命，Host不Dispose借用execution；platform/Tools创建者释放自有资源，原native重开和isolated Dispose终局分开 |

已采用change内的`specs/core/layout/spec.md`持FL09-SCROLL-2D/VIEWPORT，`specs/core/interaction-editing/spec.md`持AXIS-INPUT/VIEWPORT-INPUT/后续DETAIL-FOCUS，`specs/adapters/rimworld17/spec.md`持平台输入/后续ADVANCED-EDIT。其`design.md`说明锚点/反例，`tasks.md`仍为未实施；FL的`docs/development/0.9/extension-plan.md`持产品顺序。Tools的对应消费顺序见[本地计划](EXPANSION-PLAN.md#已采用目标与交付顺序)，不复制这些FL目标为当前运行保证。

原END/H1/H2继续区分相容隐藏与真正退休：同key新mount不自动续旧稿/能力，跨关闭长稿归应用pending-edit或明确owner。仅窗口失焦不等于隐藏/失资格/丢native capture；原生IME权威不迁入Tools，新增跨层文本接缝才规定实际索引单位。后续modal不向同key新实例回送焦点，K1/OS桥仍为后续ADDED。

## 当前舞台：US r6／FL v3 实测成果已交

按 DSP-VS-TOOLS-A001 r1，Tools 本地实现与授权实测已由 RPT-VS-TOOLS-A001 r13 交付；r14 补齐独立包使用入口，r15 修正源账并交冻结双包。原舞台 WO-VIRTUAL-STAGE-US-WINDOW-20261107 r6 已完成 PM 技术／产品核收：覆盖当前 1.7 隔离舞台及构建交付，Game17 仅构建／包装。用户最终验收仍待完成，真实游戏及其他未验层见文末。原舞台目标已结束；本次协定／lessons／规格收口是新的文档目标，不重开产品实施。现行要求从[规格](specification.md)进入，本页维护实现、接受范围与待验状态，不提供执行授权。

### 实际输入与会话

- Current09／Release／net10／x64，实际本机 1.7.5000 rev1275、中文／DPI96；新 Native 跟随当前1.7接口，不设小构建号上限，保 FL API／能力、StatusRevision 及模块／会话防错。Offline 与 Game17 独立交付，旧 All／参数和 Legacy08 合法条件保留。
- 唯一 US r6 完整 provider 为 `UsSettingsWindowPreviewProvider`／`coahuilite.universalsqueaker/settings-window`，MVID `db8e5a70-b391-4e61-8c77-dfc318c49fb4`；FL carrier-v3 neutral／native17 MVID 分别为 `5ea548d4-5a81-4650-97d5-e1225442f1b6`／`76ae2e76-4b33-406d-853e-977a7f4fd44c`。不与 p2／p5／v1／v2、另一目标或第二 US 程序集混载。
- 默认嵌入完整窗：Native71148／session `681f60b0845d46d2b0e817e090981fd7`／Host4／definition0，省略 AuthorDirectory／Watch，无作者文档 owner；来源是实际 provider 内 D 资源，不编造作者事务修订。Background／独立state，visible=false／focused=false。作者 InitialSize 使用目标有效逻辑视口；每callback仅一次原 WindowShell.Draw，外框、36高标题／关闭、导航、正文、帮助、页脚与 D inline Styles 均已实际绘制查看，空列表完整处于原clip。
- 新 v3 作者事务另为 Native33700／session `76afb368846d41b5be44d62e16fc37d8`／Host4，由唯一原 stdio writer 观察 `us.settings.author`。作者仍是原 Layout.Schema2.xml／inline Styles，无独立 Styles.xml；US owner 执行实际16→18→16，Tools作者写入0。它不是默认嵌入会话，也不是下文旧r4～r10的XML错误／last-good会话。

### 同源操作、目标与图像

- 原 opaque 地址100→75提交后读回 model75，保未提交 invalid draft `-`；导航、调音／高级展开、帮助自然叶缓存与筛选展开均沿原owner一次操作。过滤 mount40 的 scroll7 跨1280×800（请求UI1.5、有效1.0416666）→2560×1440／UI1.5→1920×1080／UI1保留，同mount、selection mount22、展开及draft保态。后续正常导航关闭帮助，viewport221／content136时原合法clamp到0；不强恢复7。证据：`target-sequence.json`、`navigation-help-cache.json`、`author-live-coordinate-state.json`。
- 原逻辑 Host-window 点命中 mount22；作者会话三个目标及恢复目标的 Hit／imageSource 帧分别一致为10180、10200、10218、10240。观看／有效UI只反算一次，不再减page／scroll。工具条与RPC已接合：已采用像素、请求／有效UI与限制可见；无稿同步，有稿保留并标待应用，实际应用／拒绝均保原语义。命中证据为 `author-live-coordinate-state.json`；目标稿证据为 `target-sequence.json`、`target-editor-apply-reject.json`。
- 同selection两类导出已实际查看：`embedded-qualified-clean.png` 为1920×1080，Host／geometry／selection frame39800；`embedded-qualified-inspection.png` 为1320×900，对应三帧39804。同canonical node／mount22，clean scope不清选，检查图恢复原选框与独立overlay。各自source保Host／session、definition、目标与观看关联；见 `qualified-exports-and-performance.json` 及两图 `.source.json`。

### 原作者 Styles 采用、恢复与释放

- Font18修订 `28cb88845cd3da80aca0fd654d03bd916133d06b2a0af98bd9f3689c5c33299b` 实际 accepted／hostsCommitted1，definition1→2；帮助标题 requested／effective／paint Small18，图／source的Host／geometry／selection均104000。
- 恢复D修订 `84fab6adde61ef8e609d45943ea060cf6673ce94c49ac5804065a12e3732ee02` 实际 accepted、skipped=false、rejected=false、hostsCommitted1，definition2→3、status3→4。D保Font16／RowHeight30／Gap6／Breakpoint660／筛选Scroll Fill=true；watch无pending、failedVersion为空、last-good为D。`restored-d-target.png` 为1920×1080／UI1／definition3，Host／geometry／selection均191450；帮助标题 requested／effective／paint Small16，正文 requested／effective Small16并实际查看。正文自定义Draw未发布单独paint-font fact，原绘制来源为TextForDrawing→UiTextFonts.Resolve(ctx)。model75、draft `-`、mount22、filter40 scroll7及帮助／筛选展开保留，空列表300×35完整位于300×123 clip。
- 原事务 documents/measure/stop后Stopped，calls203478→203478；previews/close host4后Host NotFound、owned documents Unknown owned preview、计量归档／Capture／Hit Closed，原opaque地址Closed／connection-closed／attempted=false。随后tools/disconnect，Native33700 exit0、descriptor closed，目标／待导出、输入后端、资产与独立引擎Dispose返回；默认71148亦正常exit0。原控制器57152空闲保留，无预览lease。原live3／旧地址不可复用。

### 证据与使用入口

以上运行原件均在本机 ignored `dist/virtual-stage-20261107/tools-a001/usv3-final-20261108/`：正式 `style16-final/RPT-VS-TOOLS-A001-r13.md`、`embedded-initial.json`、`embedded-transcript.json`、`style18-observation/adoption-and-first-pump.json`、`style16-final/restore-adoption.json`、`style16-final/restored-d-target.png.source.json`、`style16-final/normal-close-and-release.json`、`embedded-default-close.json`。这些运行证据不随公开源码归档分发；本机独立包的 `checks/US-r6-FL-v3.inputs.json` 保实际依赖／原件完整路径。

独立Offline的完整默认嵌入命令及正常关闭见[USE首段](USE.md#独立-offline打开当前-us-r6-正式完整窗口)；Game17伴随包／完整workbench与历史组合分开。独立包源码为 `source-form.zip`，不是根部 `sources/`。r14使用修正原件在 `dist/virtual-stage-20261107/tools-a001/usv3-use-closeout-20261108/`。

r15 最终冻结入口为本机 ignored `dist/virtual-stage-20261107/tools-a001/usv3-ledger-closeout-20261108/GUIDE.md`；该根下两独立包及各自 `source-form.zip` 保 r15 身份。`source-state-review.json`、`package-consistency.json` 与 `RPT-VS-TOOLS-A001-r15.md` 只证明当时源／包／归档文档一致及无编译重包，不覆盖之后的源文档修订。**本次 2026-11-08 协定／规格对账仅改本地文档，未进入 r15 包／归档，也未新建包或运行。** r15 冻结包内“PM待判断”保其出具时点，后续主题仍只规划。

当前源[扩展规划](EXPANSION-PLAN.md)首段已按原舞台 WO r6 修正接受状态：当前 1.7 隔离舞台及构建交付已获 PM 技术／产品核收，Game17 仅构建／包装；用户最终验收仍待完成。[规格](specification.md)到该规划的直接文档状态缺口已闭合。本次仅为当前源文档状态勘误，不影响原运行证据及 r15 冻结身份，也不授予后续扩展实施权。

## 规格事后对账：静态来源与真实差量

本节对照原 TOOL-01～06／STAGE-01～07、原舞台 WO r6 和 r13～r15 原证据，检查当前 dirty／untracked 源码的直接连接。规格持要求、协议持方法含义、USE 持实际用法；本次未改产品行为。下列“新增”指原获授实现中增加的可选保证，不是本次新开发，也不撤销旧场景。

| 要求与差量类别 | 真实 producer → Tools 入口 → consumer | 可复用依据与边界 |
| --- | --- | --- |
| TOOL-01／02：既有双工具、当前 1.7 要求的兑现与状态勘误 | 实际本机模块／FL 能力 → `LocalNativeBuild`、`ToolsCompatibility`、既有 build/stage → Offline／Game17 与 descriptor | r13 两构建、r15 两包；不锁小 build，保实际模块防混配、API／能力门及原 All。Game17 不代签游戏运行。 |
| STAGE-01～03：既有完整视口／同源窗要求补录 | US `UsSettingsWindowPreviewProvider.InitialSize`／正式 presentation、FL `UiWindowShell` → `ToolsApplication.Development/Windows`、`VirtualStage.Draw` → 同一 Host 图形／检查 | r13 默认嵌入与作者会话分别取证；每回调一次 shell.Draw，目标有效逻辑视口与桌面观看分开。旧 page／三参注册不新增窗壳或预算前提。 |
| STAGE-02：已授权实现新增的目标编辑细化保证 | `VirtualStage.TargetConfigured` → `PreviewBehaviour.TargetEditor`／`stage/editor/edit/apply` → 原工具条与 RPC 共用采用／稿状态 | r13 `target-sequence.json`、`target-editor-apply-reject.json`；无稿同步、有稿保留、应用／拒绝共用动作。旧 `stage/configure` 仍立即配置。 |
| TOOL-03／STAGE-04：既有同源读／命中要求补录 | FL 原 `UiToolConnection.HitTest` → `ToolsWorkspace.Hit`／舞台一次反算 → 人类选择与 `Get-UiKitToolsHit` | r12 组件页与 r13 US 命中各保输入；读取不连接／选中／捕获／推进，操作另走原 opaque 地址。新点读取的完整 draw 条件不限制旧读取／操作。 |
| TOOL-04／STAGE-05：既有作者事务／保态要求补录 | US 原 XML／inline Styles 与 FL 文档事务 → `documents/*`、原 Host → 图形／来源／语义 | 旧 f8e 会话 XML 错误／last-good 链与新 v3 Font16→18→16 分列；r10 scroll 失败不改签，r13 保 scroll7 及后来合法 clamp0。仅显式启用预算的作者承担纯测量条件。 |
| TOOL-05／STAGE-06：既有干净／inspection 保证补录 | FL `SuppressSelectionOutline` 与原 draw walk → `SuppressTargetAnnotations`／`VirtualStage`、`NativeFrameExporter` → PNG／source | r13 两图各自帧来源；clean 不清选重选，inspection 恢复呈现。v1 viewport 为桌面、frame 为 backbuffer，旧带描边 page-only 的 Unsupported 保留。 |
| TOOL-05／STAGE-07：已授权实现新增的可选文档调用计量保证；历史 Cpu 标签释义 | 原 `UiDocumentService.Pump/ReloadAll` → `DocumentCallMeasurement`／`documents/measure/*` → 有界 epoch／首提交／后续 Repaint 关联 | r11 组件与 r13 US 样本不混签；同步 elapsed，默认关闭，停止冻结、读取不 Pump。目标总调用／bake等待／合成／编码／RPC 分列，独立 CPU／prepare／GPU／GC／Kernel／FPS 仍未知。 |
| TOOL-06／STAGE-07：既有正常释放与交付要求补录 | 原 shell／Host 及文档 owner → `ToolsApplication.Close`／`LocalUiBridge.Dispose` → Closed 地址、纹理／输入／资产／引擎释放 | r13 `normal-close-and-release.json`、默认关闭原件；r14 用法与 r15 包装分别保身份。本次只 static 对账，不重演关闭或给旧失败改判。 |

US r1、FL 原 producer 的 partial 状态保留；其所缺的下游完整窗证据由 r13 在匹配 US r6／FL v3 下提供。US 资源清单的独立纠正与原既有检查通过不回填 r1 UiLogic fail；FL 两条 TEMP lane 和基线 BASE-3／BASE-5 流程 fail／个案放行也不由本次文档更正关闭。

## 当前 US r6／v3 的有限性能观察

以下是r13原始窗口／状态，不混旧r4或r11数值。单位为ms（次数／帧另标）；原值及序列分别在上述r13根的 `embedded-performance-summary.json`、`author-initial-render-cost.json`、`style18-observation/quiet-window.json`、`style16-final/restore-adoption.json`、`style16-final/watch-quiet-difference.json`。

| 实际输入／计量范围 | 原值 |
|---|---|
| 默认窗model75／draft `-`／帮助筛选展开／scroll7，60次原arrange／draw | 均值0.6365616667／0.2541316667；最大1.5621／1.8874 |
| 同输入64帧完整目标调用，targetFrame9062～9125 | 含宿主设置与US prepare+arrange+draw，同步elapsed均值1.862984375、最大2.7604 |
| 同窗口bake／GPU等待，桌面合成 | 均值7.5816203125／0.0037；最大12.9985／0.013 |
| 仅观看Fit／1:1／pan窗口 | 原工作计数Full增量0，Reused增量110 |
| clean导出frame39800 | 读回／编码elapsed13.8034 |
| 同稳定D输入3次hosts/read | 客户端墙钟29／31／31，均值30.3333333333；含调度／传输／25ms轮询 |
| 作者新进程初始model100、帮助筛选收起、未开文档计量 | 首目标帧总调用5.9283，随后17帧均值0.8597588235／最大6.5101；bake均值0.6996117647 |
| 新US Font18首次提交Pump／恢复D提交Pump | 6.159／3.354；sequence56212／137405，后续原Repaint66460／147654 |
| Font18提交后同修订Quiet快照 | 29596次，总23.3317，均值0.000788339640492，单次0.0002～0.0217 |
| 恢复D后同修订Quiet快照 | 26759次，总19.2817，均值0.000720568780597，单次0.0002～0.0338 |
| 同D／definition3 watch-on／off／on有界Quiet | 84／86／86次；均值0.000630952381／0.000637209302／0.000695348837 |

Pump是原UiDocumentService.Pump调用的同步elapsed，含内部I/O、锁与调度等待，排除Tools整理、RPC、绘制及普通Host第二次Pump；它不是独立CPU。Pending不混入Quiet。watch-on/off/on的两段均值差为-0.000006256921374／0.000058139534884ms，均低于0.0001ms计时粒度，不能据此量化watch增量或宣传收益。首提交与恢复、Quiet各保原修订／definition和输入；默认嵌入入口没有文档owner，不能代作Pump样本。

`desktopComposeCpuMs`虽含Cpu字样，实际为Stopwatch同步合成elapsed；bake含GPU等待，不是独立GPU。独立CPU／prepare／GPU／GC／Kernel／FPS仍为null；`cost/read`无作者window cost provider仍为Unsupported/no-provider、数值null。默认嵌入历史首用未捕获，作者新进程首目标帧与后续窗口另列，不相减拼出独立prepare，也不把RPC往返换算为Kernel／FPS。

## 当前可用

- 同一 Tools 的隔离 Legacy08/Current09 配置、stdio 与当前用户 pipe；外部 writer 单资格，读取不推进，显式 owner 操作后读回。
- 真实作者 provider、XML/inline style 事务、last-good、手动 reload 与显式 watch。兼容身份保草稿/展开/滚动，C# 变化仍须重建重启。
- 原 Host 持续绘制，按需树/子树、源模板行列、窗口与 clip、上次 arrangement、父预算、声明/prepare 输入及解析值。同一 draw walk 选中高亮，无复制 renderer。
- 独立 1.7 原生后端、字体/编辑桥、原尺寸目标和真实 backbuffer PNG；隐藏路径实际读回 visible=false、focused=false。正式 US 同源 WindowShell 已接合；真实游戏 Window 宿主仍未验，组件页或旧区域页不代签完整窗。
- Game17 开发伴随入口已存在，可构建/包装；实际游戏宿主尚未验收。
- Native17可选原文档调用计量：显式Pump／ReloadAll同步elapsed、按源status／definition epoch和watch状态分组、首个实际提交与下一原Repaint关联；默认关闭，读取不推进。它不接管FL文档调度，也不等于原窗口可选cost provider。

US 是外部作者输入，不内嵌 US 业务或 Kernel。Legacy08 的 C4 提供行为页与屏幕标记页，较早 provider-u1 为历史固定基线；Current09 当前完整窗及旧整页各自采用情况见本页对应输入，各自证据不混签。


## 历史输入与阶段证据：p2／v1／v2

以下按原输入保留阶段事实，不是当前缺口清单。r4～r10的Host4指Native49004／session `f8e67856d4f0495d92b8e38bbe691159`；旧XML合法Gap8→错误拒绝／last-good→Gap6修复与旧Styles链均在该会话。r11／r12及上文v3各有新进程身份，不冒称同一连续Host。

- 构建和包装可独立选择 Offline／Game17，原 All／参数合同保留；新输出根同时隔离 obj 与全部产物。Current09 的两类独立构建／包已生成，Game17 未安装／游戏运行。
- LocalNativeBuild 已改为当前 1.7 接口／资源及实际模块身份，移除旧构建号／MVID 白名单；保 FL API、维护能力、文档扩展及会话核验。此次实际本机仍是 1.7.5000 rev1275，不把它写成其他输入已验。
- Native17 独立目标 RenderTexture 复用原 ImGuiGuiBackend／CameraTextureBaker；目标物理像素、原 ResolutionUtility 有效 UI 缩放、Fit／1:1／平移分开，桌面工具区不占目标预算。增量入口为 `stage/*`，旧 v1 viewport/backbuffer 含义不变。
- 组件页已有实际舞台证据：1920×1080 干净目标、桌面检查图、原 owner 操作一次／读回、选择描边、1280×800 自定义目标、有效 UI 缩放钳制及非法／资源拒绝。它们不构成完整 US 窗口的 VS-2～VS-6 通过。
- CO 后续交付的 US09 正式设置整页已实际接入，最终 `UniversalSqueaker.WindowPreview.dll` MVID 为 `94fc0903-631b-4441-9671-0e33a92a0a4d`，仅配 Current09 p2 neutral/native17。同 Host 的音量 100→75、原导航／帮助、目标／检查图和释放均已有新舞台证据；不复用 US 较早 DLL 的动作结果。该p2整页没有正式窗壳，当时VS-2～VS-6未闭合；当前r13完整窗另见上文。
- 作者文档实际读自 US 原 `Source/UniversalSqueaker/UI/Layout.Schema2.xml`，ID `us.settings.author`，外置来源且非 embedded fallback；当前无独立 Styles.xml，采用 inline Styles。watch 静默窗口内 statusRevision 2→2、pending=0；未变 reload 为 skipped 且模型 75 保留，不算实际热改或错误 last-good 证据。US 作者文件实际修改仍由 US owner 执行。
- CO 已交 FL09 `carrier-v1`（原报告 `RPT-VS-FL09-SELECTION-A001 r1`，实际DSP r2）。Tools 的 `-WindowShell` 开启 `ToolsWindowShell=true`，以 `-p:FerriteLibInput` 指定配对的 Current09 carrier，消费 WindowShell／selection presentation v1。默认旧构建不新增该依赖，不自动协商 carrier，也不验证开启态。
- 窗壳分支已接原 `UiPreviewInstance.WindowShell.Draw`，不重复单画Host；关闭由原shell释放Host，再退役Tools预览，执行器最后释放。CO 新交 US r2 完整 provider 已实际运行，MVID `e7ad44e8-2cee-4aa1-9687-ecc11867800d`，类型 `UsSettingsWindowPreviewProvider`、ID `coahuilite.universalsqueaker/settings-window`，只配 carrier-v1。Tools 消费作者静态 `InitialSize(UiLayoutPoint)`，传目标有效逻辑视口，通用居中／钳制而不硬编码 US 尺寸；不把此能力加给旧 page-only 入口。
- 新完整窗的中文 Native17 实际图已查看：1920×1080／UI 1 中，原政策请求 1280×820，face=(320,130,1280,820)，原 ContentRect=(340,166,1240,764)，原完成帧 ShellChrome 标题带为36。外框、标题、关闭、原导航、内容、帮助和页脚来自原链；同 Host 音量100→75已提交读回，调音／高级展开经原操作一次返回。该输入不连接真实游戏目录数据、保存、诊断或 Remix 确认。
- 新接缝已在Tools组件页实际消费：选框与整Host描边开启时导出1920×1080干净目标，保原node key／mount=6，clean帧仍更新selection frame=Host frame=22；后续检查帧恢复选框及独立诊断overlay。两图已直接查看。原page-only构建带描边时仍明确Unsupported，旧失败证据保留。
- 完整窗同 selection 的两类导出已有实际帧：干净目标1920×1080的 Host／geometry／selection pass 同为20348；检查图1320×900同为20366。node key、mount=22、Host=4／definition=1不变，作者修订和原 ShellChrome 一起入元数据；干净图无选择墨线／Tools overlay，检查图恢复，均已查看。证据位于本轮 ignored `dist/virtual-stage-20261107/tools-a001/us-window-r4/`。
- 原Host4已完成原XML合法Gap8采用、重复属性拒绝／last-good、修复Gap6采用，以及真实inline us-text-body FontSize18采用／绘制和恢复16；模型75、未提交无效草稿`-`、mount22及过滤／帮助展开保留。US空列表修复被同窗采用：已核1920×1080／UI1下文字300×35完整处于300×123的原clip内。证据沿原r5～r10通知保留，不重演该链。
- 同源完整窗已实际操作1280×800（请求UI1.5、有效1.0416666）、2560×1440／UI1.5及恢复1920×1080／UI1；Fit／1:1／pan、工具区和桌面变化不换Host／definition。仅观看变化的原工作计数full增量0、reused增量176。非零滚动7在观看及小目标中保留，但小目标切大目标／UI1.5后实际读0，未签跨缩放保态通过。FL后续交付指出US准备顺序提交中间旧预算，当时由US owner修复并准备配对产物；后续r6／v3结果另见上文，旧r10失败不改签。
- CO已交冻结carrier-v2原 `UiToolConnection.HitTest`。Tools 的 `-CoordinateHitTest` 开启 `ToolsCoordinateHitTest=true`，同时要求 `ToolsWindowShell=true`，并以 `-p:FerriteLibInput` 指定配对的 Current09 coordinate-hit carrier。默认关闭态不证明该组合或其消费。显式构建已有协议／PowerShell消费者：原逻辑坐标读取、舞台一次反算、独立显式选择及版本／目标资格错误。新Native17进程已在Tools实际组件页消费：1280×800 UI1的Fit／1:1平移、1920×1080 UI1.25均命中同canonical按钮／mount6；读取不选不采样，原Capture／Queue一次将计数0→1，Stale保选择，双图和正常关闭已有证据，位于 `fl-v2-hit-r12/`。这不是US完整窗、popup／disabled／capture或游戏宿主的动态通过；原391 neutral checks不代签新入口。
- 经PM批准阶段边界，原Host4通过previews/close正常关闭，原连接Closed／旧地址Closed、文档入口不再可用，随后tools/disconnect正常exit0，descriptor closed。新C#进程的证据另记身份，不冒称Host4。

## 历史成本：c4／US u1 固定输入

迁移未改四项目 C#/XML 或原运行回路，保留原 c4 Release、US u1 收起页、1320×900 窗口/900×840 主预览的既有观察，不为换根重跑无关矩阵：

- 12 次 hosts/read 客户端往返均值 105.720ms、最大 121.4775ms；12 次 capture 均值 109.338ms、最大 130.6904ms，包含协议/调度/解码，不是 Kernel 或 FPS。
- 32 个不同真实 geometry pass 完成，12876..12938；60 次原 Host timing：arrange 均值 0.189ms、最大 1.095ms，draw 均值 0.341ms、最大 1.7017ms。
- watch 稳定期历史报告 3→3、pending=0。短 CPU 窗口不作因果差分结论。
- 无作者 window cost provider 时返回 Unsupported/null；没有无 Tools 进程增量、更新期增量成本、GC/GPU/FPS 测量。

这些数字属于原固定输入，不是本次 C4 或新构建的性能测量。

## 历史舞台成本与当时缺口

早期Tools组件页有实际原 Host 的32个不同 geometry pass，以及60次 arrange／draw原计时聚合；`stage/read` 分列目标调用、原后端离屏bake/GPU等待、桌面合成CPU，导出单列读回／编码成本。原 Host arrange计时不等于真正重排次数，工作计数中的 reused／full 分开。

历史p2 US 设置整页（1920×1080、UI 1、中文）的独立实际结果保存在本轮 ignored `dist/virtual-stage-20261107/tools-a001/us-page-r2/`。原 Host 的32个不同 geometry pass完成，原60次 arrange／draw计时、离屏bake／GPU等待和合成CPU各按原来源记录在 `measurements-summary.json`；`cost/read` 仍为 Unsupported/no-provider、数值 null。这些结果不代签正式窗壳、热改首次／稳态或真实游戏成本。

历史r4／carrier-v1完整窗在上述1920×1080输入、语音页／过滤与帮助展开状态下，原32个geometry pass为20342..20404；最后60次原arrange均值0.03365ms／draw均值0.18575ms。64帧舞台调用（含prepare/arrange/draw）均值0.25841ms，离屏bake/GPU等待2.94256ms，桌面合成CPU0.00190ms；所取窗口包含导出／采样，不是无仪器基线。干净图读回／编码17.2777ms；各3次实际 hosts/read 和 capture 客户端往返均值46.58773ms／46.26173ms，包含调度／序列化／传输而非Kernel或FPS。watch状态2→2、pending=0。完整序列、来源及最大值见 `us-window-r4/measurements-summary.json`。prepare独立成本、热改首次／稳态、GC／独立GPU计时及无Tools差分仍未知；原cost provider仍Unsupported/null。

原Host4关闭后，Tools已新增上述有界计量并通过自己原作者XML／原生调用路径取得真实采用、后续采用及watch静默样本，数据和新进程身份位于 `us-window-r4/release-pump-r11/`。该输入是Tools组件页，首次Pump2.6326ms、后续恢复0.4953ms不代签US采用成本；当时尚未取得的US同事务提交／恢复与Quiet现已由上文r13新v3会话补齐。原Host4历史首次耗时不能回算，独立CPU／prepare／GPU／GC／Kernel／FPS仍未知。

上述“当时未知／未闭合”仅约束对应旧输入，不能用后续r13数值回填。历史字段“桌面合成CPU”同样是原同步elapsed标签，不代表独立CPU。

## 未验与保留失败

- 准确 1.6、物理键鼠/wheel/IME、真实游戏 Window/Settings 及其生命周期仍未验；5000 参考不能代签。
- headless 文字 extent 为零，只支持结构/状态，不支持像素、字形换行或 FPS 结论。
- FL PageLifecycle／containment 的原TEMP两lane因访问拒绝保fail，历史US UiLogic失败与r10跨缩放scroll7→0失败保各自输入；未改fixture／阈值／ACL或绕过拒绝。
- 原截图查看工具曾对同一 PNG 呈现不同文字内容；逐字节相同原件不支持“Observe 导致漏字并已修复”的因果说法。判断应直接看实际 PNG，保留独立语义读回。
- 当前Tools授权舞台成果已交；真实游戏运行、准确1.6与上述未知性能分层没有由脱机结果代签。完整要求仍见[舞台规格](VIRTUAL-STAGE.md)。
