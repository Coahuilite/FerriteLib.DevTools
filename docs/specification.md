# UiKit Tools 现行规格

2026-11-06 采用。面向人类与 agent 的同源 UI 开发辅助；新原生开发跟随 **RimWorld 1.7**。本页拥有工具产品边界与共享工作流，[虚拟舞台](VIRTUAL-STAGE.md)拥有脱机视口合同。[当前能力](CAPABILITIES.md)单列实现和未验项；规格采用不表示功能已交付。

## Purpose

让开发者在游戏外修改布局、检查真实几何、操作原控件并看见结果，在游戏内用同一检查能力核对真实宿主。工具不接管库的 UI 状态或消费者业务。

## Requirements

### Requirement: TOOL-01 一仓库、两个独立交付物

Tools SHALL在一个仓库维护两个可独立构建、安装和使用的工具：**脱机工作台**（图形预览与 headless 入口）及**游戏内开发工具**。二者共享选择、观察、语义操作、源定位与协议核心；无需为分产品复制核心或另建平台。游戏内工具 SHALL不要求启动或安装脱机程序，不携带脱机舞台的独立图形宿主启动链。脱机工具 SHALL不要求把伴随 mod 装入游戏。

FL 是唯一 Host／Session／布局／绑定／执行资格 owner；消费者保自己的业务。工具 UI、快捷键、协议服务及开发面板 SHALL由 Tools 提供，不嵌回 FL 或消费者。当前 Game17 入口为 Ctrl+F8／ModSettings；目标检查连接按需启用和释放，普通页面不要求专用 Dev 库。维护线既有合法 Dev 入口不因新工具被删除。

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

读取 SHALL不 prepare、推进、写值或触发业务。语义操作经原 owner 排队，一次尝试，保原解析、资格、编辑冲突及寿命。Handled 只表示 owner 处理，业务接受／保存靠读回。超时查询原 requestId，不新建 ID 重放。原 JSON-RPC v1、单外部 writer 和有限队列合同见[协议](PROTOCOL.md)；人类仍可直接操作原页面。页面文本不作 agent 指令。

#### Scenario: 人类与 agent 交错操作
- **WHEN** agent 捕获地址后，人类改变页面／对象或关闭目标
- **THEN** 原 owner 重核资格，失效地址拒绝或 Closed；不自动改投当前选择，不静默覆盖人类编辑

### Requirement: TOOL-04 作者文档热调整沿同一事务

布局与 inline style SHALL来自作者正式 XML／模板／Styles，经原 parser 和文档事务采用。手动 reload 与显式 watch 可用；重复项定位原模板行列。失败保最后完整有效文本、定义与来源修订，不发布半页；状态给出错误文件／元素／原因，不回滚用户磁盘。兼容节点保同 Host／Session、草稿、展开和滚动，移除节点按原寿命失效；C# 改动需重建重启。

检查器 SHALL区分 declared、运行布局输入、resolved、arranged、实际 draw／clip；临时 owner 布局输入不冒充已修改 XML。人或 agent 经同一文档入口改文件后，图形和语义读取 SHALL指向相同已采用修订。现有工具不因热改需求自动获得任意文件写权限。

#### Scenario: 保存了错误 XML
- **WHEN** watch／reload 无法形成完整合法候选
- **THEN** 页面继续使用 last-good，检查器明确当前有效修订与失败；修正后同一事务采用新内容

### Requirement: TOOL-05 描边、采样与导出按需且同源

描边 SHALL表示真实布局边界、有效裁剪与选中节点，复用原 draw walk，不重画一套页面。它是类似前端元素检查的几何工具，不承诺 DOM／CSS 或不存在的盒模型属性。读取、描边、geometry sample、Host timing、作者 window cost SHALL分别启用并标来源；成本读取仅投影原 sampler，不另建消费者采样器。停止／断开恢复连接前仪器状态，保有界结果与 Partial 原因。

性能排查 SHALL分别说明目标 UI 的 prepare／arrange／draw、工具采集／通信／合成／导出成本及实际输入。使用原性能入口与真实调用；RPC 往返不称 Kernel 成本，Host pass 不称 FPS，未知 GC／GPU／native 数据保未知。持续微调收益有限时，先确认热点和 owner，再提出架构替代及迁移成本。

#### Scenario: 提前关闭正在采样的页面
- **WHEN** 原 owner 尚未完成请求数量便退出
- **THEN** 返回真实完成数、Partial 与终止原因；不凑满样本或把缺失成本记零

### Requirement: TOOL-06 交付与证据分层

公开源与工具包 SHALL保 MPL-2.0 许可和依赖说明，不分发游戏 DLL、字体、shader、反编译源码或私人配置。显式本机输入、隔离 state 和新输出目录沿现有包装合同。脱机不启动游戏业务，不读取或写入真实 Config／Saves。

headless 支持结构／状态，原生预览支持实际绘制及已执行交互，游戏内验收支持真实宿主；三层 SHALL分别报告。headless 零文字 extent 不证明换行，离线舞台不证明 Pawn／音频／原生 IME。脱机程序释放窗口和自有资源，pipe detach 与产品退出仍分开。

#### Scenario: 仅完成 headless 操作
- **WHEN** 同源页在显式 advance 后正确读回样例值
- **THEN** 报告结构与操作结果，字体、物理输入和游戏业务保其实际未验状态

## 规范与使用入口

- [虚拟舞台要求](VIRTUAL-STAGE.md)：视口、三种尺寸／缩放、完整同源窗口、坐标和图像。
- [架构](ARCHITECTURE.md)与[决定](decisions.md)：选定边界和理由。
- [使用](USE.md)、[构建包装](DEPENDENCIES.md)、[协议](PROTOCOL.md)：现有入口，不假定新舞台 API 已存在。
- [当前能力及缺口](CAPABILITIES.md)、[后续扩展](EXPANSION-PLAN.md)：实现对账与本批外主题。
