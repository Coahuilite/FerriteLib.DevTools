# 当前能力与未验边界

## 能力规格对齐与未修差距

| 能力 | 已有实现 | 证据边界 |
| --- | --- | --- |
| 独立工具 | Offline 从内置页或显式作者注册启动。Game17 是可选开发 Mod，Ctrl+F8 或 Mod 设置打开。两者使用同一检查核心。 | Current09 默认构建接受 FL 0.9.x 及所需文档扩展；游戏内生命周期须在游戏中另验。 |
| 有界读取 | `hosts/read` 和 `targets/capture` 支持真实子树和预算。`workspace/read` 默认且固定为 128 个节点；反馈保留 Host、原 status/reason 和预算。 | 只有 `no-live-host-with-identity` 表示对应 Host 缺席；未知子树、未物化节点和截断不是 Host 关闭。见[有界子树用法](USE.md#在当前目标里缩小读取范围)。 |
| 一次操作 | 捕获当前连接的不透明地址，由原 owner 尝试，按原 requestId 取终态。 | 实际组件页曾读回 activations 0→1；可处理不等于业务接受。超时不重放。 |
| 作者文档 | XML／inline style 经原事务采用；失败保 last-good，兼容状态保留。 | 嵌入页无外置文档 owner 仍可用；有文档能力才有 reload/watch／调用计量。 |
| 图形舞台 | Native17 将原目标绘制与桌面观看分开；通过原完成帧溯源导出，无第二套 renderer。 | Headless 只覆盖结构和状态。物理输入、IME、实际游戏宿主不由离线绘制代签。 |
| 退出 | 预览注销和清理结果分开，最近 16 份关闭结果保留首因和后续原因。pipe detach 保 Host，stdio EOF 退出自己的宿主。 | 正常关闭和正常 detach 有历史实测；异常 Dispose 分支仅静态检查。 |

[布局声明检查](USE.md#检查-schema-2-页面声明)通过所选 Neutral DLL 的解析器和属性校验器读取真实文件。曾在 0.9.0 和实际设置页上检查 119 个容器，零诊断；模板未知属性、拼错模板引用和样式 token 分别有定位。静态声明不验证动态几何或交互。

### FL09 合同与来源定位

以下路径相对 **FerriteLib 源码或文档包**。`docs/specification.md` 持有 FL 行为合同，`docs/development/0.9/tools.md` 说明开发接口。Host／Session、原布局、绑定与动作资格归 FL。DevTools 只对当前 Host 的事实作有界观察，不以另一个进程或相同节点名重建事实。`docs/openspec/specs/contracts/developer-tools/spec.md` 说明工具接口；后续规划与现有能力分开，见[扩展规划](EXPANSION-PLAN.md#已采用目标与交付顺序)。

- 默认构建不要求 WindowShell、coordinate hit 或 owner sampling。显式构建要检查各自的能力版本；`tools/info` 返回构建能力与所选 Host 的实际可用条件。
- 原生坐标只反算一次观看映射，再交原 Host-window 命中。page-local arrangement 不是当前窗口坐标。读取不选中、不 capture、不推进；真实操作仍用当前连接的不透明地址。
- 通用计时使用 FL 的 `UiToolConnection.OwnerSamplingVersion=1`。在具有该能力的历史配对上，Tools 自有组件页曾读回 NotSampled → Armed → Complete、Partial/missing、同 ID 不重启及关闭后的原归属。它不是外部消费者或原生 A/B 的计量。范围与单位见[协议](PROTOCOL.md#通用host数值计时)。

### 证据与使用入口

当前产品以签入源码、所选构建参数及制品 `identity.json` 为准。**下述历史运行的原始日志、截图、收据和配对包仅本机留存，公开源码不含。** 历史记录说明特定输入上观察到了什么，不是安装清单。独立包从[Headless 组件页](USE.md#用-headless-打开组件页)开始；有作者 DLL 时再选[可选原生窗口](USE.md#可选打开作者提供的原生窗口)。

## 历史原生舞台观察

在 1.7.5000 rev1275、Current09、Release、net10/x64 下，US 完整窗使用 FL 原生模块 `76ae2e76-4b33-406d-853e-977a7f4fd44c` 与 provider `db8e5a70-b391-4e61-8c77-dfc318c49fb4`。嵌入页与显式作者目录分别在独立会话运行：前者没有作者文档事务；后者通过原作者事务采用 inline Styles。该隔离舞台与构建交付已完成当时的技术核收，Game17 只覆盖构建／包装。

- 同一窗口提交音量 100→75 后读回 75，保未提交的无效草稿。过滤项 mount40 的 scroll7 在 1280×800、2560×1440 和恢复到 1920×1080 的合法范围内保留；后续内容变化后原 owner 合法 clamp 到 0。较早输入跨缩放曾错误地从 7 变为 0，该失败不由后续结果改签。
- 干净目标图 1920×1080（frame39800）与检查图 1320×900（frame39804）保留同一选中 mount22；各自有匹配的 Host／geometry／selection 帧。原生回调只绘制一次作者窗壳。
- 作者字体 16→18→16 的实际提交改变同一 Host 的 definition，恢复后无 pending，原模型、展开和兼容草稿保留。正常关闭后原 Host 和文档不再可用；旧地址读回 Closed，进程正常退出。
- 1.7.5014 rev1195 的历史 Native17 输入修复在独立非输入桌面上通过单次 Esc、作者筛选及清除的多帧读回。仅覆盖该离线事件路径；无物理设备、滚轮、IME 或 Game17 证据。图像与语义读回各自保留来源。
- 历史可靠性对照中，同一作者 provider 和全量通知曾在变更前留下 121 个 Stale 节点；匹配的后续 FL 0.9 输入得到 121 个 Sampled 节点与 30 个可操作目标。不能由此断言全量通知必败，也不能把旧失败归因于 128 节点预算。

### 同一历史窗口的有限成本观察

以下保留原单位及输入条件。只有目标绘制、bake／等待、合成、读回和文档 Pump 等实际计时可比较，独立 CPU／GPU、GC 和 FPS 保持未知。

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

## 未验

真实游戏 Window／ModSettings 与卸载生命周期、物理键鼠／IME、完整采样扰动尚无本基线的运行证据。Headless 的文字 extent 为零，不能证明字形、换行或绘制性能。异常释放、未物化子树的部分反馈仅有源码证据。采用中的后续目标见[开发计划](EXPANSION-PLAN.md)，已承诺的舞台行为见[舞台规格](VIRTUAL-STAGE.md)。
