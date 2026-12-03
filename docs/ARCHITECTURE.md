# 一仓库、两工具、共享检查核心

[现行规格](specification.md)采用两个独立构建／安装／交付物：脱机工作台（Native17＋Headless）和游戏内开发工具（Game17）。共享 Tools 工作区与协议核心，不复制 FL，不为产品划分另造框架。build／stage 可选 Offline 或 Game17，原 All 入口保留。

`FerriteLib.DevTools` 持有选择、按需读取、有限结果、作者文档接入与 JSON-RPC owner。XML 资源内嵌于同程序集。Host、Session、绑定、布局、目标资格和原控件操作始终由外部 FerriteLib 提供。

- `FerriteLib.DevTools.Headless`：stdio 产品入口；可选当前用户 pipe。显式 owner advance；不加载游戏/GPU。
- `FerriteLib.DevTools.Native17`：独立原 ImGui/font/editor 桥；舞台复用原后端 RenderTexture／CameraTextureBaker，不复制 renderer。实际本机模块身份用于防混配，不再是游戏小版本白名单。state 路径隔离，不 Bootstrap World/Map 或真实配置。
- `FerriteLib.DevTools.Game17`：可选的游戏内开发 Mod，Ctrl+F8/ModSettings 打开 lifetime-owned ToolsWindow；独立于玩家运行路径。未来生态开发面板也由这个可选 Mod 提供，FL 和消费者不反向引用它；未启用时不注册快捷键、不建立面板或调试连接。
- `tools/DevTools.Client.psm1`：同一个 Start/Find/Connect/Invoke/Receive/Stop 客户端；不另立协议实现。

同进程仅加载一份与所选宿主相符的 FL 0.9.x。原 `IToolsPreviewProvider.Register(metrics, translation, measurementSource)`、反射三参 Register 与 `Register(UiPreviewContext)` 保留；context 将作者目录、语言与原 documents/prepare 合同交作者，Tools 不引用 US 业务。

接收线程只入队，UI owner 串行执行；读取不推进 UI。外部 writer 单资格，stdio 与 pipe 互斥；人类仍可操作同一原页。pipe detach 保窗口，stdio EOF 退出自己的进程。队列与结果有界，超时查原 requestId，不能重放副作用。

不传 `--stage` 保原桌面布局合同；启用舞台后目标游戏画布与桌面观看区域分离，侧栏／桌面窗只改变观看映射。目标事件通过同一矩形反算至原 backend，原 owner 持绑定与捕获。目标资源／导出由桥释放，FrameRenderer 仍独占原 ImGui host／render feature。显式窗壳构建对非null WindowShell只调用一次shell.Draw；原page-only分支不变。关闭先由原shell／Host owner释放自有预览，再由Tools资源owner处置Tools创建并拥有的执行器；作者shell只是借用执行器，不因借用取得Dispose权。其他外部图片、文档和业务资源仍按各自owner释放，见[TOOL-06](specification.md#requirement-tool-06-交付与证据分层)。完整 US 窗口接合与注记能力见[能力表](CAPABILITIES.md)；完整要求仍见[VIRTUAL-STAGE](VIRTUAL-STAGE.md)。游戏内工具不携带该脱机宿主启动链。

## 有界观察与资格不另建权威

通用数值采样由FL原Host持有，公共原生Window／Shell／Host入口写预分配标量；Tools只通过同一连接的队列／ledger发起请求、在目标调用之间读取不可变快照并导出。它不依赖作者provider或Tools自有preview；Tools仍区分owned-preview与external-live-host，原window-cost provider、geometry、文档调用计量各自独立。显式OwnerSampling构建不改变默认入口条件，未启用不加载新接缝。完整计时范围、嵌套与未知值见[协议](PROTOCOL.md#通用host数值计时)。

人类workspace和agent读取同一FL Host；节点读取遵守各自预算，截断、布局／绘制来源与寿命随结果返回。反馈保原status/reason与Host，不把一次NotFound推作Host关闭或臆测隐藏／移除。构建能力与当前宿主／Host条件分别报告，实现及未验见[能力表](CAPABILITIES.md#能力规格对齐与未修差距)。有限子树是已有入口，不通过读取来导航、排布或无界物化。

预览注销与资源清理结果分开；关闭时每项独立安全退出都尝试一次，失败按原owner及阶段汇总，既不因前项异常跳过后项，也不重放非幂等Dispose。Tools不代管作者preview内部的借用资源；pipe detach和产品退出保持不同寿命。关闭结果及有限留存见[协议](PROTOCOL.md#关闭结果与清理失败)。

FL持有效几何、clip、topmost及执行资格，Tools只把桌面观看反算为原Host-window点；不能复制一套命中树。page-local arrangement与completed-draw pointer region不互换。消费者保通知策略与业务接受；普通NotifyChanged不新增当前可见／真实变值过滤门。US Kernel诊断、sampler和Pawn标记仍归US。
