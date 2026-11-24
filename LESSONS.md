# UiKit Tools lessons

`yetone/magpie` 教训孵化池。复盘、Seen 与晋升按 [MEMORY / Working protocol](MEMORY.md#review-and-lessons)，产品状态按[能力表](docs/CAPABILITIES.md)。

## Review checkpoint

- **Owner:** 由生效任务指定的 Tools 复盘责任人。
- **reviewed_at:** 2026-11-22T19:51:02+08:00 (Asia/Hong_Kong)
- **2026-11-22 静态复核：**接续检查纯文档提交 `fd15a6d` 的 Tools 职责／范围澄清及[能力表](docs/CAPABILITIES.md)。Tools 保持原配对与宿主，不因 FL 内嵌原型新增依赖。独立 Headless、离线包或 FL／US 游戏冷启动不能代签 Tools 的 Game17、物理输入或原生渲染；1.7 引用缺口也保持未验。本次未重跑运行检查，不增加 Seen。
- **继承自 2026-11-14 的 Headless 计量：**新配对与旧 Current09 入口均构建并实际 Headless 启动（零警告／错误，exit 0）。新入口观测到 NotSampled → Armed0 → Complete2、同 ID 不重启、后续调用不增数、Partial2/4／missing2、替换计数与关闭后保持原预览归属。Tools 工作区 XML 经既有产品入口构建并推进；未验像素、原生窗口、游戏、controlled-clock 或真实 US A/B。
- **继承自 2026-11-14 的包装：**stage 的 identity 投影曾漏传 owner capability；修复投影后保留 r1，以同一二进制生成 r2。r2 的实际 identity 与包内 Headless 均为 `ownerSamplingVersion=1`、配对 MVID 准确，启动 exit 0；Source Form 和收据归 r2。
- **历史追溯：**`git show c101b88:LESSONS.md` 保留 2026-11-08／11-09 已覆盖检查点、2026-11-14 原计量／包装记录与原晋升判断。

## 历史结果的来源不能由当前存活字典重算

- **行动：**选择原Host时固定结果的owned-preview／external-host归属，关闭／detach后沿原身份保留；用当前存活字典判断当前可用性，不反推历史来源。
- **原因与证据：**本次最初的计量读回在preview关闭后重查`previews.ContainsKey`，把同一Tools组件样本从`tools-owned-preview`改成`external-live-host`。ignored `dist/p0-fltools-20261114-02/headless-product.json`保修复前complete／retired反例；修复在SelectHost保存归属，`headless-delivery-product.json`实际读回关闭后仍为同一preview／Partial。未把这份数据冒称US。
- **范围：**Tools 脱离式结果的来源分类；既有 Host liveness／NotFound 合同不变。
- **Seen:** 2026-11-14（原实际复盘日期）。

## 采用状态和编辑稿不能只接其中一条路径

- **行动：**修改目标工具条或增加外部立即配置入口时，沿同一 owner 核对采用通知→已采用状态→编辑稿：无稿同步，有稿保留；显式 Apply 才清 pending，拒绝保稿及原目标。复用原工具条／RPC 的实际读回，不以配置成功或一个标签变化代替两者一致性。
- **原因：**早期舞台源形的目标输入只是局部字符串，Apply 直接调用 Stage.Configure，没有采用通知与 pending 区分；r13 原 owner 完成该处返工。若只修有效目标或只改输入，远程采用后会留下过时工具条，或覆盖人类未应用稿。
- **证据与范围：**本轮静态读历史 package-offline-02/source-form.zip 的 PreviewBehaviour，以及当前 [TargetEditor](Source/FerriteLib.UiKit.Tools.Native17/PreviewBehaviour.TargetEditor.cs) 和 TargetConfigured 接线；r13 原报告和 live-ready 通知明确记录修复。原 `target-editor-apply-reject.json` 记录合法应用后 pending=false、非法宽度稿为0时拒绝且保1920×1080有效目标；`target-sequence.json` 记录外部采用1280×800时仍保1920×1080待应用稿，无稿同步另由原报告及接线支持。运行身份与证据根见[能力表](docs/CAPABILITIES.md#证据与使用入口)。这是 Tools 原生目标编辑器规则，不改变旧立即配置、业务编辑器或旧 page/provider 条件；本轮没有新增失败复现或运行。
- **现有执行入口：**[STAGE-02](docs/VIRTUAL-STAGE.md#requirement-stage-02-三个独立参数与可用分辨率)与[协议目标稿](docs/PROTOCOL.md#工具条目标稿与已采用目标)已持该保证，本次补齐规格场景，不复制第二套稳定合同。
- **Seen:** 2026-11-08（本区首次实际完成复盘，1个有效日期；未把事件发生日或重读计作多日）。
