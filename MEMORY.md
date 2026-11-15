# UiKit Tools working memory

## Working protocol

### Local map

Use the adopted Task state, Standards and verification, Lesson promotion and Review timezone entries here. Project state owns global goals, authorization and cross-change responsibilities; scoped records, such as OpenSpec changes, retain their work and evidence. Each fact has one authority at its proper scope: link details instead of maintaining copies. Current focus does not enlarge a record's scope. Preserve existing authorities, including START; use STATE.md only when a needed project-level authority is absent, through authorized adoption/migration. MEMORY / Knowledge holds cross-task knowledge; LESSONS holds active lessons. Optional todos are plans/views. Workers report through responsible owners, not new ledgers.

| Entry | Scoped authority and owner |
| --- | --- |
| Task state | The calling conversation supplies the effective WO/DSP/TASK and this worker's scope. Its Coordinator owns dispatch, receipt and task dependencies; ProjectManager retains project goals, authorization, technical acceptance and user-acceptance routing. These records retain their original scopes. This repository has no START, TODO or separate project-level STATE. [CAPABILITIES](docs/CAPABILITIES.md) owns implementation facts and unverified conditions, not authorization. Return original evidence through the assigned owner; do not create a competing task ledger here. |
| Standards and verification | The authorized Tools maintainer owns [AGENTS](AGENTS.md), [specification](docs/specification.md), [VIRTUAL-STAGE](docs/VIRTUAL-STAGE.md) and [PROTOCOL](docs/PROTOCOL.md). Select checks from [DEPENDENCIES](docs/DEPENDENCIES.md) for the affected host/profile and the effective assignment. Preserve the bans on new unit tests/cases/equivalent probes and on unauthorized runtime, player-data, Git or external operations; no automatic full-suite gate. |
| Lesson promotion | The assigned Tools documentation/engineering owner maintains [LESSONS](LESSONS.md). Engineering and work/review rules go to the applicable section of [AGENTS](AGENTS.md); behavior guarantees go to [specification](docs/specification.md) or [VIRTUAL-STAGE](docs/VIRTUAL-STAGE.md); protocol/use details go to [PROTOCOL](docs/PROTOCOL.md) or [USE](docs/USE.md). Merge an existing equivalent. Cross-product or management rules stay with their responsible owner and are reported through the assignment, not copied into this repository. |
| Review timezone | Asia/Hong_Kong, adopted for this local update on 2026-11-08. Read an actual clock and record completed reviewed_at with its UTC offset; retain historical Seen meanings without backdating. |

### Resume, update and close

Keep the agreed goal, scope, authorization and completion conditions distinct from findings and plans. State identifies usable artifacts/evidence, unmet conditions, dependencies, owner and next action. Separate facts from hypotheses. Use existing fields or compact prose; retain detailed plans only when order matters to safety, permission or coordination.

Before consequential retries, reconcile uncertain records against actual work. An active label proves neither a live process nor permission; a worker report is not acceptance. Check only uncertainties affecting the next action. Missing permission or unresolved conflict stops the affected operation, not independent authorized work. Explicitly deferred work stays deferred.

Update the responsible source on material changes, not every command. Before interruption/handoff, fill only gaps preventing safe continuation. Defects stay in task state; LESSONS does not replace repair. Blockers name affected work, resolver and resumption condition. Continue while authorized action can advance the goal; otherwise return the blocker without polling unchanged state. The host or existing goal runner supplies activation.

At substantive closeout, compare results with original acceptance and relevant checks; never weaken the contract to fit implementation. Label evidence static, build, runtime, not run or unobservable, with release separate when needed. Reuse it while artifact, inputs and conditions remain applicable; changed premises reopen only affected conclusions. Distinguish implementation, delivery and acceptance. Close satisfied scope, retain outstanding acceptance at its owner, and remove completed activity under retention permissions once results/evidence are accessible. Closing or archiving a scoped record must leave project routing and other obligations reachable. No permanent Done diary or mandatory per-session handoff document.

### Knowledge maintenance

Route work to task state, established specifications/decisions to their existing sources, and reusable failure rules to LESSONS. Admit to Knowledge only facts whose loss could change a future decision or cause costly rediscovery and which no better source sufficiently holds. Keep conclusion, scope/exceptions and necessary evidence; omit cheaply recoverable environment facts and routine success logs.

Merge or replace affected items rather than append session notes. Reassess when relevant versions, implementation, decisions or counterevidence change; age alone does not expire knowledge. Hypotheses stay with investigations. Mature knowledge moves to an existing specification or procedure, leaving a useful pointer only; a small independent fact needs no separate document.

Compact affected Knowledge on update; review remaining content at phase closure or when duplication, staleness or reading cost warrants it. A size budget triggers review, not truncation. Preserve identifiers, values, units, version boundaries, user decisions/exceptions, evidence limits, unmet acceptance and recovery; route obligations to task state rather than discard them. Consult original sources when unclear. Before removing sole necessary conclusions/evidence, establish an accessible responsible source and repair references. Retain history only for concrete evidence, recovery or accountability needs, not an overflow archive. Read the result for the next task; add no compaction diary.

### Review and lessons

Review uncovered work before substantive delivery, handoff or waiting. At start/resume, recover interrupted reviews and uncovered earlier workdays. Across midnight, use the next natural checkpoint, not clock polling. Inspect actual changes, artifacts, existing verification, corrections and rework for avoidable failures or thin verification; reassess relevant lessons. Reuse evidence; no new work means no review or marker rewrite. Issues and comments are optional inputs.

Use one owner and reviewed-through checkpoint per scope, with actual covered work/evidence and reviewed_at. Store it in LESSONS if present, otherwise existing task state; transfer it with a pointer when LESSONS is created. Include uncommitted work and relevant corrections; date or Git HEAD alone is insufficient. Start from the authorized baseline, advance only through reviewed work and expose gaps. Coverage is not acceptance or repair. Create no file solely for a marker without a need for persistent continuation.

Read an actual clock at start/resume and review checkpoints. Use the declared named Review timezone, not worker machine settings; record reviewed_at at completion in ISO 8601 with UTC offset. Count its local calendar date; cross-midnight reviews count only on completion, delayed reviews are not backdated. Record timezone changes without reinterpreting old dates. If clock/timezone is unknown, retain findings and defer date-based counting.

Active lessons need a usable rule, why, evidence and scope from real errors, rework, corrections or verification omissions; apply them immediately within permissions. Existing requirements need no Seen threshold. Merge equivalents. Seen counts distinct completed-review dates finding fresh supporting evidence, at most once per date; rereading one incident, duplicate reports or elapsed days do not count. At three such dates, move a valid, actionable rule into its mapped stable entry; merge existing equivalents or correct/retire invalid rules instead. If authority or destination blocks promotion, retain an owned pending action in task state; do not claim completion.

Promotion connects the rule to its work/review trigger, action and necessary passing evidence in the entry's existing format, without adding testing or other permissions. Keep only useful migration pointers and needed evidence in LESSONS. Later violations attach to the existing rule: check its reach, clarity or validity, without resetting Seen or duplicating it. Lack of recurrence alone does not justify retirement. Maintain lessons within retention permissions; review and ordinary success require no new lesson or report.

## Knowledge

- 兼容条件与证据分层沿[现行规格](docs/specification.md)和[能力表](docs/CAPABILITIES.md)读取；后者区分当前输入、历史失败与未验，不在此复制状态或数值。
- 源文档和冻结包是不同对象；r13运行、r14用法、r15源账／包装的身份与可复用范围见[证据与使用入口](docs/CAPABILITIES.md#证据与使用入口)。更新本地文档不更新旧包。
- 活动源码与旧demo转发／恢复条件见[迁移清单](docs/MIGRATION.md)；不为只读历史根部署第二套工作协议。
