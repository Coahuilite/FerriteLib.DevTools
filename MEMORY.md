# UiKit Tools working memory

## Working protocol

### Local map

The maintainer or change owner follows the map for the Tools scope they own. For a bounded assignment use the authorized brief, repository instructions, applicable host/profile and existing checks; return evidence to the assigning owner. Only the owner of a review keeps its checkpoint, time and Seen for that scope. One person may hold both roles.

Select by authority, effective version and scope first, then by topic. An applicable adopted contract governs the promised behavior even if implementation differs. A draft, example, archive, comment or name may locate a decision or suggest a check; it does not establish a current guarantee, observed behavior or permission on its own. Follow historical material when the task actually concerns its version or rationale.

| Entry | Scoped authority and owner |
| --- | --- |
| Task state | Use the current authorized assignment and, when working through a team, its effective dispatch. The assigning owner retains broader task coordination and acceptance at their scope. A public checkout does not require access to the team's control records. This repository has no START, TODO or separate project-level STATE. [CAPABILITIES](docs/CAPABILITIES.md) owns implementation facts and unverified conditions, not authorization. Return original evidence through the assigned owner; do not create a competing task ledger here. |
| Standards and verification | The authorized Tools maintainer owns [AGENTS](AGENTS.md), [specification](docs/specification.md), [VIRTUAL-STAGE](docs/VIRTUAL-STAGE.md) and [PROTOCOL](docs/PROTOCOL.md). Select checks from [DEPENDENCIES](docs/DEPENDENCIES.md) for the affected host/profile and the effective assignment. Preserve the bans on new unit tests/cases/equivalent probes and on unauthorized runtime, player-data, Git or external operations; no automatic full-suite gate. |
| Lesson promotion | The assigned Tools documentation/engineering owner maintains [LESSONS](LESSONS.md). Engineering and work/review rules go to the applicable section of [AGENTS](AGENTS.md); behavior guarantees go to [specification](docs/specification.md) or [VIRTUAL-STAGE](docs/VIRTUAL-STAGE.md); protocol/use details go to [PROTOCOL](docs/PROTOCOL.md) or [USE](docs/USE.md). Merge an existing equivalent. Cross-product or management rules stay with their responsible owner and are reported through the assignment, not copied into this repository. |
| Review timezone | Asia/Hong_Kong (local adoption: 2026-11-08). Historical Seen dates retain their original meaning. |

### Resume, update and close

Recover the authorized goal, boundaries and original acceptance, then the artifact, evidence, unmet conditions, dependencies, owner and next permitted action. Separate facts from hypotheses and plans. Keep ordering detail where safety, permission or coordination depends on it. Before a consequential retry, resolve uncertainty against the actual work: an active label does not prove a process is running, and a worker's report does not mean the result was accepted. Leave deferred work deferred. A blocker names the affected operation, its resolver and the condition for resuming; continue independent authorized work. The host or goal runner supplies activation, not polling unchanged state.

Update the responsible record when something material changes. Send a correction directly to whoever must act on it; change a live assignment through its existing owner and control. If the correction is already binding, fix the affected work now. For a repeatable rule, use the narrowest entry that can reach its next user. Repetition alone changes neither authority nor scope.

Before handoff, fill only gaps that would prevent safe continuation. At closeout, compare the result with the original contract. For a claim that changes acceptance, permission, release or the next action, ask: if it were false, would the available evidence look different? Use the relevant code, caller, artifact or permitted observation; if they cannot distinguish the two outcomes, narrow the claim and leave the unverified condition with an owner. Distinguish static, build, runtime, not run and unobservable; delivery is not acceptance or release. Reuse evidence while its inputs and conditions hold. Close satisfied scope without hiding open acceptance or breaking project routing. Retire completed activity only under retention permissions after the needed result and evidence are reachable; no session diary is required.

### Knowledge maintenance

Keep task state, defects and untested hypotheses with the work, and contracts or procedures at their owning entry. Keep Knowledge as a thin index to authoritative sources. If losing a fact would change a future decision or cause costly rediscovery and no better source covers it, use an undated topic card. Keep at most five per repository; do not open an empty card. In each card, identify the owner, scope, authoritative sources and review triggers, then keep only the conclusion, exceptions and evidence needed to use it. Merge affected entries rather than appending a session log. Reassess on relevant version, implementation or decision changes or on counterevidence; age alone does not invalidate knowledge.

Compact affected material on update; review the rest at phase close or when duplication, staleness or reading cost warrants it. A size budget calls for review, not truncation. Preserve necessary identifiers, values, units, version limits, decisions and exceptions, evidence limits and recovery; route outstanding acceptance to task state. Consult original evidence when unclear. When a specification or procedure takes over, establish that source and repair direct references before removing the sole useful account. Retain history for concrete evidence, recovery or accountability, not as an overflow archive or compaction diary.

### Review and lessons

The designated review owner recovers interrupted or uncovered work at scope start/resume, including earlier workdays. Before substantive delivery, handoff or waiting, inspect uncovered changes (including uncommitted work), artifacts, corrections, rework and existing verification. Use the next natural checkpoint across midnight. No new work means no new review or marker rewrite. A bounded assignee returns findings; it does not advance someone else's checkpoint.

LESSONS is the `yetone/magpie` incubation pool for active, unpromoted lessons. The designated Tools review owner maintains one current reviewed-through checkpoint there, without appending a review log. If LESSONS is absent, keep the checkpoint in existing task state and transfer it with a pointer if LESSONS is created. Start at the authorized baseline; record the work and evidence actually covered, reviewed_at and any gaps, not just a date or commit. Use a fixed history reference when prior coverage is needed. Coverage is neither acceptance nor repair.

The review owner reads an actual clock at scope start/resume and review. At completion record reviewed_at in ISO 8601 with UTC offset in the agreed Review timezone. Count the completion's local date, even across midnight; never backdate a delayed review. Record timezone changes without reinterpreting old dates. If time or timezone is unknown, keep the findings and defer date-based counting.

Keep a lesson when a real error, correction, rework or missed check yields a reusable action: record why, evidence and scope. Apply it within authority now; an accepted requirement never waits for Seen. Merge equivalents. Seen counts distinct completed-review dates with fresh supporting evidence, once per date; duplicate reports, rereads and elapsed days do not count. On the third such date, put a valid actionable rule at the mapped work or review entry with its trigger, action and necessary evidence. If already there, check whether its intended reader reaches and understands it. Correct or retire invalid rules; if promotion lacks authority or a destination, retain an owned pending action. Keep only useful pointers and needed evidence in LESSONS. A later violation does not reset Seen or justify a duplicate. No automatic testing permission, new gate or mandatory lesson follows; lack of recurrence alone does not retire a rule. Observe retention permissions.

## Knowledge

- 兼容条件与证据分层沿[现行规格](docs/specification.md)和[能力表](docs/CAPABILITIES.md)读取；后者区分当前输入、历史失败与未验，不在此复制状态或数值。
- 源文档和冻结包是不同对象；r13运行、r14用法、r15源账／包装的身份与可复用范围见[证据与使用入口](docs/CAPABILITIES.md#证据与使用入口)。更新本地文档不更新旧包。
- 活动源码与旧demo转发／恢复条件见[迁移清单](docs/MIGRATION.md)；不为只读历史根部署第二套工作协议。
