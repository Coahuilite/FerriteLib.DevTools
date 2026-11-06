# 一套工作区，多个薄入口

`FerriteLib.UiKit.Tools` 持有选择、按需读取、有限结果、作者文档接入与 JSON-RPC owner。XML 资源内嵌于同程序集。Host、Session、绑定、布局、目标资格和原控件操作始终由外部 FerriteLib 提供。

- `Tools.Headless`：stdio 产品入口；可选当前用户 pipe。显式 owner advance；不加载游戏/GPU。
- `Tools.Native17`：准确 build 的独立原 ImGui/font/editor 桥；原 backbuffer 导出 PNG。state 路径隔离，不 Bootstrap World/Map 或真实配置。
- `Tools.Game17`：必要的游戏内开发伴随入口，Ctrl+F8/ModSettings 打开 lifetime-owned ToolsWindow；本轮仅编译/包装，尚未游戏验证。
- `tools/UiKitTools.Client.psm1`：同一个 Start/Find/Connect/Invoke/Receive/Stop 客户端；不另立协议实现。

同进程仅一个 FL 代际；Legacy08/Current09 的 obj 和 dist 输出隔离。原 `IToolsPreviewProvider.Register(metrics, translation, measurementSource)`、反射三参 Register 与 `Register(UiPreviewContext)` 保留；context 将作者目录、语言与原 documents/prepare 合同交作者，Tools 不引用 US 业务。

接收线程只入队，UI owner 串行执行；读取不推进 UI。外部 writer 单资格，stdio 与 pipe 互斥；人类仍可操作同一原页。pipe detach 保窗口，stdio EOF 退出自己的进程。队列与结果有界，超时查原 requestId，不能重放副作用。

当前预览是黑画布上的独立原控件页，侧栏占用同一窗口；它还没有完整游戏 Window 外框、窗口栈或独立观看缩放。未来舞台见 VIRTUAL-STAGE.md，不通过替换 renderer 近似实现。
