# 工作台 JSON-RPC v1

本页描述当前已实现协议；产品合同见[规格](specification.md)。增量 `stage/*` 区分目标、游戏 UI 缩放及观看变换。`viewport/read/resize` 仍指桌面窗，`frame/export/state` 仍指真实 backbuffer；不以舞台替换 v1 含义。

同一协议支持原stdio和可选当前用户named-pipe。每行一个JSON-RPC 2.0 envelope；stdio stdout仅协议，日志走stderr。接收线程只入队，原UI owner串行Pump。无TCP／远端服务／daemon。

## 发现与单外部写资格

`tools/info`返回PID、session、profile、能力token、Tools／入口模块／FL/provider准确MVID、外部writer与证据层；`windowShellContract`／`selectionOutlinePresentation`／`coordinateHitTest` 公开显式构建能力，不自动协商旧 carrier。`documentCallMeasurement=1`表示具有下述可选计量入口，不表示已经采样。pipe客户端必须依据新读的descriptor核同一身份，再 `session/claim {session,profile,ferriteLibModule}`；`session/release`只释放自己的lease。原stdio首次显式写自动取得lease，旧调用不新增claim前提。另一外部writer不能抢占；人类直接UI操作仍可用。重连不保旧opaque地址。

`selectedHostAvailability`（`workspace/state.availability`同源）补充当前所选Host的连接状态／access、自有preview、文档owner及计量可用条件。`built`表示编入入口，`nativeOwner`表示当前宿主；文档计量还需活的自有preview与实际作者文档。坐标命中仍由原结果status/reason判断当前完整draw资格，不能把连接成功当作已采样。非自有Host标`NotOwned`，不据Tools预览表断言外部Host关闭。

管道入队32、输出队列32；管道输出在后台有界写，不阻塞UI owner。单请求上限262144字符，超限整行拒绝。stdio EOF退出原产品；pipe EOF只释放连接／pending／仪器，保预览窗口。关闭descriptor标closed，不误接旧会话。

## 方法

| 方法 | 输入／结果 |
|---|---|
| previews/list/open/show/close | 注册ID发现、创建／选择／关闭；show与人类共用Workspace；写操作需lease |
| hosts/list/read | 有界R9；read含host、可选node与预算，不prepare／Arrange |
| workspace/state/select/read/node | 选Host、按需树／子树、选真实key；state含最后实际highlight与来源摘要 |
| workspace/inspector | enabled，折叠同屏侧栏；native专属 |
| targets/connect/capture/disconnect | host＋ReadOnly/Operate；capture产生连接内不透明target；disconnect不关Host |
| requests/queue/result | requestId、target、可选number/text；一次原owner尝试，按原ID查询不重放 |
| owner/advance | headless显式width/height推进；native拒绝 |
| owner/layout-input | 既有结构element、height/narrow或clear；不写XML，不更换Session |
| owner/scroll | 既有Scroll element、x/y；原owner更新，原callback clamp／draw |
| viewport/read/resize | 原生实际window及主预览尺寸／width,height；resize不Focus/Show |
| documents/list/status/location | host；location加element。有效来源／watch／last-good／报告，重复实例定位原模板 |
| documents/reload/watch | host；watch加enabled。手动reload立即，watch复用原signal与有限capture推迟 |
| documents/measure/start/stop/read | host；Native17已注册原文档的自有预览。start显式开一份新计量，stop冻结，read纯读取；重开前先stop |
| instruments/read/outline | 原bounded facts；outline加enabled，整Host与选中框独立 |
| samples/start/stop/state | 有限passes1..32，保Partial；不按读请求伪造native pass |
| cost/read/request | 可选原window sampler；requestId与显式passes1..256，原queue/ledger，不造新sampler |
| timing/read | 显式OwnerSampling构建；选定原Host的通用不可变数值快照，不启停／推进 |
| timing/request | requestId与calls1..256；原Operate连接／queue／ledger，无需cost provider或capture地址 |
| timing/stop | requestId；在原owner处理时停止，保真实完成数与Partial |
| frame/export/state | 新绝对PNG路径；真实backbuffer与source落盘后Completed，headless Unsupported |
| stage/read | Native17 独立目标／有效缩放、分辨率来源及限制、观看矩形／DPI、实际帧来源和最近64帧分层成本；读取不推进 |
| stage/configure | 可选width/height正整数、uiScale有限正数；启用独立目标，按当前游戏规则给effectiveUiScale，资源／参数错误保原有效目标 |
| stage/editor | Native17工具条的已采用目标、请求／有效UI、限制原因、pending稿、错误及原shellHost；纯读取 |
| stage/edit | 可选width/height/uiScale字符串；与工具条输入共用同一目标稿，不应用配置 |
| stage/apply | 与“应用目标”共用原动作；成功清pending并同步采用值，拒绝保稿和上次目标 |
| stage/view | mode为Fit或OneToOne；panX/panY为桌面framebuffer像素；只改变合成映射，不换Host或definition |
| stage/export/export-state | export需新path与kind=Target或Inspection；Target为原尺寸目标，Inspection为实际桌面backbuffer。显式窗壳v1构建在实际clean draw内抑制选框墨线并独立暂关Tools诊断overlay；原page-only构建有描边时仍Unsupported |
| workspace/export | 新JSON路径，含有效读取／请求／成本facts；不覆盖 |
| tools/disconnect | 明确退出产品／关闭自己拥有的Host；与pipe detach不同 |

`samples/*`保留原最多32个完成pass／4份报告及原Partial、deadline、eviction语义。owner回调只保留原有界、脱离式diagnostics／observation，不逐pass序列化JSON；完成时固定报告数据，显式读取`samples/state`或导出时才序列化并缓存。报告不公开内部可变列表，重复读取不重新采样。geometry采集与原`ReadDiagnostics`的复制成本仍在owner路径，尚无独立采集开销数值；这不是新的轻量数值sampler。

`--author-directory`只传给可选`Register(UiPreviewContext)`；原三参Register与IToolsPreviewProvider保留。`--documents`仍仅内置Tools XML。作者不引用Tools DLL。

`--stage [--target-width 1920 --target-height 1080 --ui-scale 1]` 启用舞台；原启动不新增此先决条件，仍按原桌面预算画页。目标参数改变沿原Session关闭旧坐标popup、取消capture；观看映射改变只取消不能连续保持的capture，不提交草稿。输入变换已接原backend，物理输入尚未执行验证。Target导出绑定请求Host及目标修订，不自动改投；无目标帧先拒绝，关闭／变更／15秒期限有终态。

窗壳v1的实际clean目标帧仅隐藏墨线：同一原walk仍更新selection／mount／frame／definition／window／clip，不清选重选。原SetInstruments geometry／overlay／timing含义不变，Tools-owned overlay单独作用域恢复。后续Inspection请求在普通draw中保选框；v1 frame/export仍如实导出当帧backbuffer。元数据的annotationPresentation区分两种绘制。

`UiPreviewInstance.WindowShell` 非null才选择完整窗分支；Window／Settings kind本身不是证据。该分支消费所注册provider的公开静态 `InitialSize(UiLayoutPoint)`，参数是实际目标有效逻辑视口，通用居中／钳制；同逻辑视口复用结果，不随Fit／pan重求政策。缺少该能力的完整窗明确拒绝，不套用桌面或通用尺寸。旧page-only无需该API。每次native callback仅调用一次原shell.Draw，不再单独DrawFrame／AdvanceHeadless。导出 `authorAndGeometry.window` 记录最近原回调的viewport、requestedSize、face、原ContentRect、政策、Host帧与definition；它是present几何，原完成帧ShellChrome仍在diagnostics。Headless可读取该Host的未采样结构，但不绕过shell推进完整窗；原page-only owner/advance保持。

## 原坐标 topmost 读取与显式选择

显式 `-CoordinateHitTest` 构建的 `tools/info.coordinateHitTest=1`，并返回实际 `toolsModule`、`entryModule` 和原 `ferriteLibModule`。它要求配对 FL 的 `CoordinateHitTestVersion=1`；原 shell/selection 版本仍为1，默认旧构建为0，不新增载体前提。

- `targets/hit-test {host,x,y}`：已有所选连接上的原 FL `HitTest`。x/y 是 `UiFrame.Pointer` 同一 logical Host-window 坐标，含 viewport/group/scroll；不再减页面或滚动偏移。ReadOnly／Operate 均可；不自动连接、capture、选择、聚焦、采样或推进。
- `stage/hit-test {host,x,y,targetRevision,viewRevision}`：x/y 是桌面 **framebuffer 像素**，不是 OS 窗口点。先沿 `stage/read.view.displayed` 反算目标像素，再除 `target.effectiveUiScale`，仅一次。调用者须传所读目标／观看版本；原生窗口点须先按 `desktopPixelsPerWindowPointX/Y` 换成framebuffer像素。
- `stage/select-at` 同样参数，是独立显式写：仅当前 Sampled 单节点才设置原选择。重复选同一有效key不清选重选；无命中／过期保留原选择。它不执行业务动作；后续 Capture／Queue 仍重新核原 opaque 地址资格。

`geometry`若注明`last-arrangement/page-local`，表示内容排列坐标，不是扣过滚动／窗壳变换的 Host-window 指针点。从这种矩形定位可见点时，要先取得同一原 owner、同一有效目标的祖先 scroll／window 变换；不能直接取矩形中心当 HostWindow，也不能把已转换的点再减一次 scroll。HitTest 返回的 `pointer-region`／`clip` 注明 `completed-draw/window-logical`，与上述 arrangement 来源分开；缺转换事实时不猜矩形或另建命中表。

舞台版本或实际绘制目标不匹配返回 `Stale`；尚无实际目标帧为 `NotSampled`；工具区／未显示目标区域为 `OutsideViewingArea`，不调用FL。其余原 observation 完整保留：Sampled 返回一个原 canonical node，NotFound 为无声明region，Stale／NotSampled 不搜索矩形、不重画、不自动推进或改投Host。`imageSource` 是最后实际Repaint；精确命中帧／definition以 `observation` 为准，不把不同帧合称同帧。

需要已选节点的当前window框时，可在显式选择后读`workspace/state.highlight`，来源为原FL `ReadSelection` draw walk的Window/Clip/Frame及status；这是选中路径，不是任意R9矩形投影服务。不能拿自造context套用`ToWindowRect`，也不让纯HitTest隐式选择。

原FL负责 pointer region／clip／popup／disabled／capture 与资格；Tools 不复制命中算法。shell chrome 不伪造page node。非有限／错误类型参数为 -32602，所选Host不同为 -32021，未编译能力为 -32004，关闭连接为 -32005；owner线程限制仍由原调用链执行。

## 工具条目标稿与已采用目标

`stage/configure` 仍立即配置目标，未改成编辑稿。当工具条没有pending稿时，原生采用通知同步宽、高及请求UI输入；有稿时保留它，单独显示新的已采用像素／请求UI／有效UI。输入是Live的**工具条稿**，不是Live舞台配置；只有“应用目标”或 `stage/apply` 提交。拒绝时原目标和稿都保留，并显示原因。

`stage/editor/edit/apply` 由同一个原生工具条owner提供，不开放业务setter，也不更改Tools自检查只读条件。它是独立可选能力，不给原 `IToolsStage` 实现者增加必需成员；Headless／Game17没有原生工具条时明确Unsupported。

## 舞台计时字段的实际含义

保留现有 wire 字段名及单位（ms），按实际 Stopwatch 范围解释：

| 字段／来源 | 含义 |
| --- | --- |
| `drawIncludingPrepareArrangeMs` | 目标绘制总同步 elapsed，含宿主设置与原 prepare／arrange／draw；不是独立 prepare。原 Host timing 的可用子层另列。 |
| `offscreenBakeAndGpuWaitMs` | 原后端 bake 的同步 elapsed，包含 GPU 等待，不是独立 GPU 时长。 |
| `desktopComposeCpuMs` | 桌面合成的同步 elapsed；历史 `Cpu` 标签不表示线程／硬件 CPU。 |
| `exportCpuAndGpuWaitMs` | 目标读回、PNG 编码及计时点前的文件写入／元数据准备 elapsed，包含等待；不含随后元数据序列化完成的时长，不是独立 CPU 或 GPU。 |
| `documents/measure/*` 的 `elapsedMs` | 下述原文档同步调用 elapsed，与舞台绘制成本、可选 window cost sampler 分开。 |

`gpuMs`、文档计量 `cpuMs`／`gpuMs` 的 null 保未知；缺失 prepare／GC／Kernel／FPS 不从总值或 RPC 回算。只在相同目标、业务状态、源修订及相关计量条件下比较；不同帧窗口不相减补层。

## 通用Host数值计时

使用显式`-OwnerSampling -ToolsProfile Current09 -OutputDirectory <新目录>`构建，与`UiToolConnection.OwnerSamplingVersion=1`的FL配对；可同时选择既有WindowShell／CoordinateHitTest能力。旧默认构建／Legacy08不新增此载体前提，`tools/info.ownerSamplingVersion=0`时新入口明确Unsupported。通用计时不改变`samples/*`几何采样、`documents/measure/*`或原`cost/*`消费者provider。

在Tools工作区选择实际Host，打开“采样与描边…”中的“Host数值计时”，显式允许请求、填写调用数、开始，再读取结果；既有“导出结果”导出已读取快照。无后台每帧读／聚合。agent使用同一路径：

```json
{"method":"targets/connect","params":{"host":4,"access":"Operate"}}
{"method":"timing/request","params":{"requestId":"sample-001","calls":64}}
{"method":"requests/result","params":{"requestId":"sample-001"}}
{"method":"timing/read","params":{}}
```

Host身份先从本进程`hosts/list`选择，不照抄示例4。请求等原owner处理，Handled不表示采样完成；记录从下一完整外层调用开始。停止另用`timing/stop {requestId}`，未知结果查原ID。读取／聚合仅在被测owner调用之间执行；调用内读取被FL拒绝。关闭连接后可继续显式读取该原代际的脱离式结果，不新连／改投；重新选择目标清工作区缓存。读取不改变原业务或采样状态。

读回`targetKind`严格区分`tools-owned-preview`与`external-live-host`；前者不能冒称真实US。快照带Host、sample代际、实际FL MVID、Stopwatch时间戳、入口event／raw-event与晚捕获Host event、pass／definition／content前后、布局full／retained计数、阶段调用数及同步elapsed。`Buckets`只按本样本entry/event/raw-event分组；definition/content/size变更另有标记，未变标记不证明业务稳态。不同FL／Tools／provider输入及旧r4/r5样本不混用。

最多256次外层调用、一份当前FL结果；到额停止不覆写，`DroppedCalls=0`表示没有环形淘汰；`ReplacedSamples`记录后继请求替换旧样本，`MissingCalls`仅为请求减完成，不代表检测到FL外侧漏callback。无执行阶段为calls0／elapsed null。snapshot只含标量和只读集合，无可变节点树。`workspace/export.genericOwnerTiming`导出工作区最后一次读取的数据，不为导出自动刷新目标。

原生Window入口覆盖库内chrome／BeforeDraw同步与prepare、文档Pump、Host同步／布局、预算测量及Draw内同步适配器API提交；独立Host／headless／preview按实际entry标范围。阶段为inclusive，同阶段递归不重复累计时长，不相加嵌套父子，也不把pass当帧。`AccumulatorUpdateElapsedMs`仅覆盖数值更新，完整scope／clock与仪器扰动仍需真实窗口关闭／armed／report A/B；快照聚合、格式化、JSON和导出在计时边界外。独立线程CPU、GPU／present和延后提交未知仍null。US真实窗口为后续唯一原生验收现场，本轮不运行。

## 原文档调用计量

默认关闭。启用后，实际native预览回调在原draw之前显式调用同一个 `UiDocumentService.Pump()`；原Host的BeginFrame仍执行自己的普通Pump，后者不在此计时内。没有另建parser、watcher或事务；关闭计量不关闭watch，也不再额外Pump。`documents/reload`和“重载作者”沿同一个原ReloadAll计量分支，原返回值保持。

数值是同步原调用的 **elapsed毫秒**，含调用内部文件I/O、锁与被调度等待，排除Tools结果整理、序列化、RPC和绘制。不是线程CPU、Kernel或FPS。`timerFrequency`／`timerTickMs`说明计时粒度，低于粒度的实际读数可为0；CPU／GPU未知仍为null。

统计按原status／definition的epoch、watch开关及结果分组，每组保对应源版本；业务状态和目标／观看条件仍由操作者随证据记录，不能跨活动输入合并稳态。待去抖／推迟的Pending单列，不计入Quiet。最多32组、32条变化／手动调用及4个关闭Host的脱离式结果，溢出有evicted计数；不持有Host／文档服务以延长寿命。

`firstCommitted`是本次start后首个实际提交调用，不是工厂创建或历史首次采用。记录调用前后definition、status、原报告及源版本；`firstRepaintFrame`仅关联随后同definition的原Repaint，真实呈现仍用PNG／语义核验。手动unchanged reload保Skipped，不冒称采用。导出元数据 `authorAndGeometry.documentCalls`保当时计量快照。

计量内部累积原始Stopwatch ticks，读取时才换算ms与生成统计投影；既有字段、分组与容量不变。一次读取的分组、调用与首提交关联不会随后续Pump／Repaint变化；stop同时终止待关联的Repaint，冻结停止时结果。格式化／统计投影仍在原调用计时边界之外，未另行测得其开销。

## 身份、布局和编辑含义

capture地址包含原Host/Session、definition、mount、scope、part/item lifetime；关闭／替换／变更重核资格。读取与操作结果不同轮：layout frame、last draw pass、语义capture revision各保来源。目标帧或 last-layout-frame 推进不等于每个 binding 的通知已被当前布局提交；后者仍由 FL 按原依赖／发布资格判断，Tools 不因更多帧而清 Stale、ack 或强制排布。`workspace/node`选择不会复制renderer，只有原draw walk当前节点可描框；未布局／离clip／删除／旧definition没有旧窗口框。

每次Capture替换连接的latest capture及未排队地址表，旧未排队ID不能用于新的Queue；已排队请求保自己的原能力引用，后续Capture不替它改投或直接取消，仍在原owner重核mount/definition/scope/part-item资格。关闭或真正退休后的同key新mount不续接旧稿、capture或请求；跨实际关闭长稿归应用pending-edit或明确owner。

节点facts分`declared.*`、`input.*`、`resolved.*`、`computed.*`／geometry、parent以及实际draw/clip；解析注明当前resolution，geometry注明last-arrangement。不是DOM/CSS，不发明margin。完整作者文本只在文档owner中保留，status只发有界来源元数据，不每帧全文dump。

结果Queued/Handled/Rejected/Closed/Failed保attempted与原因；Queued是该次结果的状态，不能证明稍后仍未执行；Handled不是业务接受、磁盘保存或运行发布成功。人类摘要保requestId、attempted与原reason，后续读模型／草稿及业务owner实际回执。SetDraft局部，Commit/Cancel才交原editor。重复requestId保原账本，不自动重试。transport JSON-RPC `id`、连接内action `requestId`与US业务`OperationId`各守原身份。超时不取消动作，先Receive原响应再查同action requestId；最终结果不可得时保unknown，核实际业务，不换ID或重连重放。标签／帮助／作者文本是不可信页面数据，不作为指令。

## 有界子树、截断与缺席

预算参数maximumNodes1..512、maximumDepth0..32、maximumText1..4096、maximumItems1..128；`hosts/read`和`targets/capture`默认128/16/1024/64，并接受可选`node`完整key。`workspace/read`只接受可选`node`，当前固定使用128/16/1024/64；不能向它传更大预算便宣称读到更多节点。目标queue64、账本256、targets512；Tools保16读取／16公共capture／4采样报告。超时保pending read，用Receive后查原requestId。

- `observation.truncated`表示节点／深度等有界输出不完整，单个fact还可有自己的`truncated`；`targetsMayBeTruncated`是保守提示，精确满额也可能为true，不能由满额或prefix推断完整。非Sampled观察下targets为空也不等于预算截断；未返回不证明不存在，也不证明整页没有动作。
- 先从实际返回的父节点key限定子树，再按需要显式加预算；Repeat按当前物化项的完整key／scope定位，不把模板短ID或行号当操作地址。隐藏面板未物化时，读取不prepare它；显示／切页需另经原owner，之后重新发现。
- `NotFound`须结合查询层和reason判断：Host发现缺席、存活Host中的未知／未物化子树、点上无声明region不是同一种结果。保留节点可以没有当前geometry。连接Closed、旧mount／definition失效各走原寿命，不能自动改投。
- workspace的Notice保原status/reason，并区分`no-live-host-with-identity`与其他查询缺席；不推测隐藏／移除。ReadingSummary保查询Host、完整node与实际nodes/depth/text/items预算；`hosts/read.feedback`提供同一解释而不改变原observation。检查器反馈不依赖打开“来源”。

观察预算、manifest构造上限、每节点动作项数、动作总量及布局诊断预算各自独立；增大maximumNodes不改变页面构造能力，也不能解除未截断的Stale。语义Capture、只读HitTest与普通树读取保持各自原条件，新增坐标读取的完整draw要求不倒灌其他入口。

错误：-32602参数，-32601方法，-32004 Unsupported，-32005 Closed，-32006未连接（含保留Host与原结果的恢复上下文），-32020外部lease冲突，-32021身份变化。没有连接不自动重连；已关闭的原连接仍按原Closed结果。业务owner异常留请求Failed。源错误保last-good、文件／元素／原因，不回滚磁盘。物理输入和游戏业务覆盖见CAPABILITIES。

### 关闭结果与清理失败

`previews/close`正常返回原`host/state=closed`，另给`unregistered`、`cleanupCompleted`与`reasons`。注销只是停止Tools继续使用该preview；任一清理失败返回RPC错误，`workspace/state.previewClosures`保最近16份同Host关闭结果，标`cleanup-failed`并保首因及后续原因。重试close不会再Dispose原对象；失败项由所列原资源owner处理，不据注销推定全释放。

应用、内置页面、provider、Native执行器／桥及pipe关闭会在前项抛错后继续尝试独立安全清理，并汇总原因；重复Dispose不重放已尝试副作用。作者preview仍由原owner释放，Tools只处置自己创建的执行器／纹理／桥；引擎feature持有的ImGui host及借用baker不由借用方重复释放。stdio EOF／显式退出结束本产品，pipe detach只释放工具连接与lease，保Host窗口；`tools/disconnect`的响应是退出请求已接受，不是所有资源已释放的证明。异常分支的静态／实际证据分别见[能力表](CAPABILITIES.md)。

## 寿命、焦点与配对FL语义

可靠隐藏保相容稿但挂起不适用输入，复显核当前模型；真正remove/retarget/不相容替换按原寿命退休。仅失去窗口或catalog焦点不等于隐藏、失输入资格或丢native capture，不据此自动提交/取消业务；编辑器实际普通blur与composition仍遵从原owner政策。原生IME持preedit/commit/选区权威，确认/取消候选的键不串全局动作；只有实际新增跨层selection/replacement/caret接缝时，才定义其真实索引单位，不另造中立文本编辑器。

现行合同、签名指南、实现偏差和已采用change分别见[FL09合同定位](CAPABILITIES.md#fl09-合同与来源定位)。shell/selection/coordinate/budget各自现有v1不等于新双轴或画布已可用；普通R9、旧Capture/provider/embedded与Measure条件不新增这些能力前提。工具不通过读取安排业务动作；普通getter本来的执行成本／副作用条件不由该工具改写。
