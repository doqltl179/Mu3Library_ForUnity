---
owns: "Where each kind of knowledge is stored (session, plan, project lessons and wiki, kit upstream, tool memory), what is never persisted, and how knowledge is promoted"
volatility: evolving
reviewed: 2026-10-09
---

# Memory Policy

## When

- deciding whether something learned should outlive the session,
- capturing a lesson after a correction,
- a tool offers its own persistent memory.

## Route Away When

- the procedure for capturing a lesson: the `kit-lesson-capture` skill,
- the handoff packet format: [handoff-contract.md](handoff-contract.md).

## Where Knowledge Goes

| Knowledge | Store | Lifetime |
|---|---|---|
| Current reasoning, scratch notes, temporary handoffs | Session context | The session |
| Progress, decisions, and open risks of active work | Plan file in `.ai/tasks/` | Until the task closes |
| The user's decision on a question an open issue asks | That issue, per «Recorded Decisions» in [issues-and-prs.md](../workflows/issues-and-prs.md) | Until the user changes it |
| Idea proposals, defer records, and their reference files | `.ai/tasks/ideas/` in the main checkout, per «Location» in [idea-records.md](../workflows/idea-records.md) | Until the user deletes them |
| A durable project fact (architecture, domain terms, local convention) | A page in `.ai/project/wiki/` | Until it stops being true |
| A project parameter (commands, branches, languages, roles) | `.ai/project/profile.toml` | Until changed |
| A project rule that departs from a core policy | A `project.guardrails` replacement in `.ai/project/profile.toml`, per «Layers and Precedence» in [ssot.md](../principles/ssot.md) | Until changed |
| A rule a tool can check mechanically (a banned pattern or API, an import shape, a file location, a format) | An automated check in the project's lint, test, or CI configuration | Until the rule changes |
| A project-specific lesson from a correction | `.ai/project/lessons.md` | Until promoted or obsolete |
| A lesson or rule that would help every project | `.ai/project/lessons.md`, and the kit via the `kit-upstream-propose` skill when step 4 of «Promotion» allows it | Until a kit release contains it |
| A user's personal cross-project preference | The tool's user-level memory | The user's choice |

For a rule learned from a correction, use the first of these that can hold it, because a check gives the same verdict on every run while a written rule works only when the next agent reads and applies it:

1. A code change that makes the mistake impossible, for example a type that cannot be built in an invalid state.
2. An automated check.
3. A written store from the table above, only for a rule whose application needs judgment a tool cannot make.

Tool-managed memory (for example auto-memory features) holds only personal preferences and pointers; project rules always live in the files above, where every tool and teammate can see them.

## Do Not Persist

- Secrets, credentials, tokens, personal data.
- Speculative rules that no review or repeated evidence supports.
- Command transcripts, terminal noise, and conversation chatter.
- Facts already recorded in code, Git history, or an owning page.
- Implementation details that will not help a future owner act.

## Promotion

1. Session → plan: anything the next step or a resumed session needs.
2. Plan → project wiki or lessons: at closeout, only what stays true after the task.
3. Lessons → wiki page, code change, or automated check: when a lesson becomes a rule the project follows, move it to the owning page, or into a code change or automated check when one can enforce it, and delete the lesson.
4. Project → kit: when a lesson, rule, or kit defect is not project-specific, run `kit-upstream-propose` only when the user asks for it or `evolution.propose_upstream` is true. Otherwise name it in the report as a candidate the user may propose. Either way, keep the lesson locally until a kit release contains it.
