# 当前能力与未验边界

## 已采用、待实施的合同

现行要求从[规格](specification.md)进入。以下是工程差距，不是第二份需求：

- 一仓库双工具已有四工程基础；脱机与游戏内工具完整独立构建／分包／安装路径尚待收口。
- [虚拟游戏舞台](VIRTUAL-STAGE.md)已授权：外部工具区、完整同源窗口、目标分辨率／游戏 UI 缩放／观看缩放、同坐标人机操作、热改及两类图像导出均须实现。
- 1.7 开发不再锁小构建号；当前 LocalNativeBuild 的精确版本／游戏模块白名单仍未修改。应跟进实际接口，保 FL API 范围、所需能力及连接身份检查。

## 当前可用

- 同一 Tools 的隔离 Legacy08/Current09 配置、stdio 与当前用户 pipe；外部 writer 单资格，读取不推进，显式 owner 操作后读回。
- 真实作者 provider、XML/inline style 事务、last-good、手动 reload 与显式 watch。兼容身份保草稿/展开/滚动，C# 变化仍须重建重启。
- 原 Host 持续绘制，按需树/子树、源模板行列、窗口与 clip、上次 arrangement、父预算、声明/prepare 输入及解析值。同一 draw walk 选中高亮，无复制 renderer。
- 独立准确 1.7.5000 rev1275 原生后端、字体/编辑桥及真实 backbuffer PNG；隐藏路径可用。当前是黑画布上的页面，不含完整游戏 Window 背景/外框/窗口栈。
- Game17 开发伴随入口已存在，可构建/包装；实际游戏宿主尚未验收。

US 是外部作者输入，不内嵌 US 业务或 Kernel。当前完整 C4 提供行为页与屏幕标记页，较早 provider-u1 为历史固定基线；不要把旧 u1 证据写成当前 C4 的新验证。

## 可复用的有限性能观察

迁移未改四项目 C#/XML 或原运行回路，保留原 c4 Release、US u1 收起页、1320×900 窗口/900×840 主预览的既有观察，不为换根重跑无关矩阵：

- 12 次 hosts/read 客户端往返均值 105.720ms、最大 121.4775ms；12 次 capture 均值 109.338ms、最大 130.6904ms，包含协议/调度/解码，不是 Kernel 或 FPS。
- 32 个不同真实 geometry pass 完成，12876..12938；60 次原 Host timing：arrange 均值 0.189ms、最大 1.095ms，draw 均值 0.341ms、最大 1.7017ms。
- watch 稳定期历史报告 3→3、pending=0。短 CPU 窗口不作因果差分结论。
- 无作者 window cost provider 时返回 Unsupported/null；没有无 Tools 进程增量、更新期增量成本、GC/GPU/FPS 测量。

这些数字属于原固定输入，不是本次 C4 或新构建的性能测量。

## 尚未闭合

- 准确 1.6、物理键鼠/wheel/IME、游戏 Window/Settings 和 r6 生命周期仍需相应 native 验收；5000 参考不能代签。
- headless 文字 extent 为零，只支持结构/状态，不支持像素、字形换行或 FPS 结论。
- Current09 原 containment 阳性对照因 TEMP 创建被拒，整套检查未全通过；迁移不修改 fixture/阈值或绕过拒绝。
- 原截图查看工具曾对同一 PNG 呈现不同文字内容；逐字节相同原件不支持“Observe 导致漏字并已修复”的因果说法。判断应直接看实际 PNG，保留独立语义读回。
- 完整虚拟舞台及观看缩放尚未实施；采用要求与执行依赖见 [舞台规格](VIRTUAL-STAGE.md)。
