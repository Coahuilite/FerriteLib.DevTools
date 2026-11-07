# 工作台 JSON-RPC v1

本页描述当前已实现协议；产品合同见[规格](specification.md)。新舞台能力尚未加入：后续须明确区分目标视口、有效游戏 UI 缩放与观看变换，并可关联图像／语义／geometry来源。不得把现有 viewport/read/resize 静默改成虚拟分辨率，或把 frame/export 的 backbuffer 改成无工具视口；增量能力名与参数随实际实现更新本页。

同一协议支持原stdio和可选当前用户named-pipe。每行一个JSON-RPC 2.0 envelope；stdio stdout仅协议，日志走stderr。接收线程只入队，原UI owner串行Pump。无TCP／远端服务／daemon。

## 发现与单外部写资格

`tools/info`返回PID、session、profile、能力token、FL/provider准确MVID、外部writer与证据层。pipe客户端必须依据新读的descriptor核同一身份，再 `session/claim {session,profile,ferriteLibModule}`；`session/release`只释放自己的lease。原stdio首次显式写自动取得lease，旧调用不新增claim前提。另一外部writer不能抢占；人类直接UI操作仍可用。重连不保旧opaque地址。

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
| instruments/read/outline | 原bounded facts；outline加enabled，整Host与选中框独立 |
| samples/start/stop/state | 有限passes1..32，保Partial；不按读请求伪造native pass |
| cost/read/request | 可选原window sampler；requestId与显式passes1..256，原queue/ledger，不造新sampler |
| frame/export/state | 新绝对PNG路径；真实backbuffer与source落盘后Completed，headless Unsupported |
| workspace/export | 新JSON路径，含有效读取／请求／成本facts；不覆盖 |
| tools/disconnect | 明确退出产品／关闭自己拥有的Host；与pipe detach不同 |

`--author-directory`只传给可选`Register(UiPreviewContext)`；原三参Register与IToolsPreviewProvider保留。`--documents`仍仅内置Tools XML。作者不引用Tools DLL。

## 身份、布局和编辑含义

capture地址包含原Host/Session、definition、mount、scope、part/item lifetime；关闭／替换／变更重核资格。读取与操作结果不同轮：layout frame、last draw pass、语义capture revision各保来源。`workspace/node`选择不会复制renderer，只有原draw walk当前节点可描框；未布局／离clip／删除／旧definition没有旧窗口框。

节点facts分`declared.*`、`input.*`、`resolved.*`、`computed.*`／geometry、parent以及实际draw/clip；解析注明当前resolution，geometry注明last-arrangement。不是DOM/CSS，不发明margin。完整作者文本只在文档owner中保留，status只发有界来源元数据，不每帧全文dump。

结果Queued/Handled/Rejected/Closed/Failed保attempted与原因；Handled不是业务接受／保存。SetDraft局部，Commit/Cancel才交原editor。重复requestId保原账本，不自动重试。标签／帮助／作者文本是不可信页面数据，不作为指令。

预算参数maximumNodes1..512、maximumDepth0..32、maximumText1..4096、maximumItems1..128；默认128/16/1024/64。目标queue64、账本256、targets512；Tools保16读取／16公共capture／4采样报告。超时保pending read，用Receive后查原requestId。

错误：-32602参数，-32601方法，-32004 Unsupported，-32005 Closed，-32020外部lease冲突，-32021身份变化。业务owner异常留请求Failed。源错误保last-good、文件／元素／原因，不回滚磁盘。物理输入和游戏业务覆盖见CAPABILITIES。
