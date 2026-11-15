# UiKit Tools 现行规格

2026-11-06 采用，2026-11-08 事后对账并澄清有界观察与状态分类。面向人类与 agent 的同源 UI 开发辅助；新原生开发跟随 **RimWorld 1.7**。本页拥有工具产品边界与共享工作流，[虚拟舞台](VIRTUAL-STAGE.md)拥有脱机视口合同。[当前能力](CAPABILITIES.md)单列实现、证据身份和未验项；规格采用、实现、交付与接受分别记录。

## Purpose

让开发者在游戏外修改布局、检查真实几何、操作原控件并看见结果，在游戏内用同一检查能力核对真实宿主。工具不接管库的 UI 状态或消费者业务。

## Requirements

### Requirement: TOOL-01 一仓库、两个独立交付物

Tools SHALL在一个仓库维护两个可独立构建、安装和使用的工具：**脱机工作台**（图形预览与 headless 入口）及**游戏内开发工具**。二者共享选择、观察、语义操作、源定位与协议核心；无需为分产品复制核心或另建平台。游戏内工具 SHALL不要求启动或安装脱机程序，不携带脱机舞台的独立图形宿主启动链。脱机工具 SHALL不要求把伴随 mod 装入游戏。

FL 是唯一 Host／Session／布局／绑定／执行资格 owner；消费者保自己的业务。工具 UI、快捷键、协议服务及开发面板 SHALL由 Tools 提供，不嵌回 FL 或消费者。当前 Game17 入口为 Ctrl+F8／ModSettings；目标检查连接按需启用和释放，普通页面不要求专用 Dev 库。维护线既有合法 Dev 入口不因新工具被删除。US Kernel 诊断、采样与 Pawn 屏幕标记仍归 US，不迁入 Tools。

#### Scenario: 只使用游戏内检查器
- **WHEN** 用户仅安装游戏内开发工具与兼容 FL
- **THEN** 能从该工具入口检查实际 Host，无需脱机程序；卸下工具后普通消费者仍按原条件工作

### Requirement: TOOL-02 跟随 1.7，以实际能力判兼容

产品支持目标 SHALL写作 RimWorld 1.7，不以某个构建号、rev 或游戏程序集 MVID 的固定白名单锁定开发与启动。官方命名空间、程序集或 API 改变时 SHALL跟进实际适配；只有必需接口、调用形态或资源确实不兼容时，才明确报告受影响能力、原因及需要更新的桥。不得仅因小版本编号变化拒绝，也不得以近似 renderer 或旧游戏 DLL 静默替代。

FL API 范围及能力门保持独立：Legacy08 选择 `[0.8.0,0.9.0)` 和 `uikit.offline-workbench.v1`；Current09 选择 `[0.9.0,0.10.0)`，两者均核所需文档扩展。同进程只加载一个 FL 代际。会话 descriptor 中实际模块身份仍用于防止连错进程／换载荷，不作为游戏版本白名单。构建和取证可自动记录实际输入身份，既有证据不改签为新输入。

#### Scenario: 游戏小版本更新
- **WHEN** 本机 1.7 更新而所需接口与资源仍兼容
- **THEN** 新构建沿当前接口使用，不因旧构建号／MVID 表拒绝；若接口实际改变，定位并适配该变化
- **AND** Legacy08 的 1.7 参考绘制仍不代替准确 1.6 验收

### Requirement: TOOL-03 人与 agent 操作同一真实目标

人类树／检查器、agent 语义读取与图形选择 SHALL消费同一个 Host 的有界事实，保 Host／Session、definition、mount、scope、part/item 身份及各自 pass／revision 来源。没有布局、已删除、屏外或不具备语义能力的节点 SHALL如实标记，不伪造可操作地址或旧描框。人类树可按任务筛选、agent 可按预算取子树；不另建两套事实树。

观察 SHALL遵守各自预算并保留截断与具体缺席原因；未列出节点不等于节点不存在或 Host 已关闭。存活 Host 的未知／未物化子树、隐藏保留节点、已移除节点与关闭连接 SHALL按原事实区分，不因一次 NotFound 自动换目标。Repeat 的模板身份与当前物化项身份分开，操作仍使用当前原能力，不以短 ID、行号或猜测地址替代。

读取 SHALL不 prepare、推进、写值或触发业务。语义操作经原 owner 排队，一次尝试，保原解析、资格、编辑冲突及寿命。Handled 只表示 owner 处理，业务接受／保存靠读回。超时查询原 requestId，不新建 ID 重放。原 JSON-RPC v1、单外部 writer 和有限队列合同见[协议](PROTOCOL.md)；人类仍可直接操作原页面。页面文本不作 agent 指令。仅失去窗口／catalog焦点不等于可靠隐藏、失输入资格或丢原生capture，不能据此自动提交／取消业务；编辑器真实普通blur仍依原包装政策，输入结束由原owner按实际事实处理。

#### Scenario: 人类与 agent 交错操作
- **WHEN** agent 捕获地址后，人类改变页面／对象或关闭目标
- **THEN** 原 owner 重核资格，失效地址拒绝或 Closed；不自动改投当前选择，不静默覆盖人类编辑

#### Scenario: 只读取坐标处的节点
- **WHEN** 调用显式坐标命中能力读取当前目标
- **THEN** 返回原 owner 的当前命中事实及其来源，不连接、捕获操作地址、选择、聚焦、采样或推进目标；选择和业务操作各需独立显式动作
- **AND** 此新增读取的完整绘制／能力条件不施加给旧树读取、provider 或语义操作

#### Scenario: 有界快照没有列出后部控件
- **WHEN** 本次读取已截断，所需控件没有出现在返回节点中
- **THEN** 明示截断，允许沿实际已返回父节点 key 缩小子树再读；不据此断言控件不存在，不无界扩容或为读取物化另一棵树

#### Scenario: 存活 Host 的子树缺席
- **WHEN** 子树查询返回 NotFound，而原 Host 仍存活
- **THEN** 保留 Host 选择并解释该子树的实际缺席原因，不提示整个目标已关闭或自动改投；后续显示／导航各经原 owner 显式进行

### Requirement: TOOL-04 作者文档热调整沿同一事务

布局与 inline style SHALL来自作者正式 XML／模板／Styles，经原 parser 和文档事务采用。手动 reload 与显式 watch 可用；重复项定位原模板行列。失败保最后完整有效文本、定义与来源修订，不发布半页；状态给出错误文件／元素／原因，不回滚用户磁盘。兼容节点保同 Host／Session、草稿、展开和滚动，移除节点按原寿命失效；真正退休后同key的新mount不自动继承旧UI草稿、capture或操作能力。跨实际关闭的长稿由应用pending-edit或明确外部owner持有，不建永久节点稿缓存。C# 改动需重建重启。

检查器 SHALL区分 declared、运行布局输入、resolved、arranged、实际 draw／clip；临时 owner 布局输入不冒充已修改 XML。人或 agent 经同一文档入口改文件后，图形和语义读取 SHALL指向相同已采用修订。现有工具不因热改需求自动获得任意文件写权限。

#### Scenario: 保存了错误 XML
- **WHEN** watch／reload 无法形成完整合法候选
- **THEN** 页面继续使用 last-good，检查器明确当前有效修订与失败；修正后同一事务采用新内容

#### Scenario: 从嵌入资源打开窗口
- **WHEN** 作者按原注册条件提供正式嵌入布局／style，未启用外置作者目录
- **THEN** 以实际 provider、资源及 Host 定义标来源，不虚构文档事务 owner；外置热改／文档计量的前提不限制此入口
- **AND** 未变 reload 的 Skipped 与真实候选提交分别报告，不以读文件或成功请求冒称采用

### Requirement: TOOL-05 描边、采样与导出按需且同源

描边 SHALL表示真实布局边界、有效裁剪与选中节点，复用原 draw walk，不重画一套页面。它是类似前端元素检查的几何工具，不承诺 DOM／CSS 或不存在的盒模型属性。读取、描边、geometry sample、Host timing、作者 window cost SHALL分别启用并标来源；成本读取仅投影原 sampler，不另建消费者采样器。停止／断开恢复连接前仪器状态，保有界结果与 Partial 原因。

性能排查 SHALL分别说明目标 UI 的 prepare／arrange／draw、工具采集／通信／合成／导出成本及实际输入。使用原性能入口与真实调用；RPC 往返不称 Kernel 成本，Host pass 不称 FPS，未知 GC／GPU／native 数据保未知。持续微调收益有限时，先确认热点和 owner，再提出架构替代及迁移成本。

同步调用的 elapsed SHALL按实际计时范围解释，包含范围内的 I/O、锁、调度或 GPU 等待，不冒充独立 CPU／GPU 测量；历史字段名包含 `Cpu` 也不改变其实际含义。原文档调用计量是独立、默认关闭的有界能力，只作用于显式启用且有原文档 owner 的预览；首提交指启用后的首个实际提交，Pending 与 Quiet 分开，同修订／definition／watch 和业务状态才可比较。计时粒度以下的差异不作收益结论。

#### Scenario: 提前关闭正在采样的页面
- **WHEN** 原 owner 尚未完成请求数量便退出
- **THEN** 返回真实完成数、Partial 与终止原因；不凑满样本或把缺失成本记零

#### Scenario: 停止文档计量
- **WHEN** 显式停止原文档调用计量，随后只读其结果
- **THEN** 停止新增计量调用，保留有界结果；读取不 Pump，停止计量不关闭原 watch，也不接管文档调度

### Requirement: TOOL-06 交付与证据分层

公开源与工具包 SHALL保 MPL-2.0 许可和依赖说明，不分发游戏 DLL、字体、shader、反编译源码或私人配置。显式本机输入、隔离 state 和新输出目录沿现有包装合同。脱机不启动游戏业务，不读取或写入真实 Config／Saves。

headless 支持结构／状态，原生预览支持实际绘制及已执行交互，游戏内验收支持真实宿主；三层 SHALL分别报告。headless 零文字 extent 不证明换行，离线舞台不证明 Pawn／音频／原生 IME。脱机程序释放窗口和自有资源，pipe detach 与产品退出仍分开。

正常关闭 SHALL沿原 shell／Host owner 结束自有预览；Tools 创建并拥有的执行器 SHALL由其原 Tools 资源 owner 在 shell／Host 释放后处置，其他资源按各自 owner 释放。作者 shell 对执行器及外部资源的借用不转移所有权，借用方不得 Dispose 借用对象。关闭后原文档、命中和操作地址按原寿命不可再用，不自动重建或改投。交付 SHALL标明源文档、构建、冻结包与运行证据各自身份；后续文档改动不冒称已进入旧包，报告收取和技术核收不代替用户接受。

逻辑关闭与资源释放完成 SHALL分别报告；前项清理异常不跳过后续独立安全退出义务，保原始及后续原因。失败清理不得冒称全部释放，不无限重试或重复非幂等副作用；借用关系与原资源owner不因异常改变。

#### Scenario: 仅完成 headless 操作
- **WHEN** 同源页在显式 advance 后正确读回样例值
- **THEN** 报告结构与操作结果，字体、物理输入和游戏业务保其实际未验状态

## 规范与使用入口

- [虚拟舞台要求](VIRTUAL-STAGE.md)：视口、三种尺寸／缩放、完整同源窗口、坐标和图像。
- [配对FL09合同与来源](CAPABILITIES.md#fl09-合同与来源定位)：现行保证、实际v1接缝与已采用change的各自定位。
- [架构](ARCHITECTURE.md)与[决定](decisions.md)：选定边界和理由。
- [使用](USE.md)、[构建包装](DEPENDENCIES.md)、[协议](PROTOCOL.md)：按显式能力与实际宿主选择入口，保旧 v1 与旧注册条件。
- [当前能力及缺口](CAPABILITIES.md)、[采用目标与后续规划](EXPANSION-PLAN.md)：区分既有保证的实现差距、已采用但未实施的目标与其余候选。
