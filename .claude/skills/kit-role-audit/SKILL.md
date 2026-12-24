---
name: kit-role-audit
description: "Audit the boundaries of agents, skills, and stack packs for role-governor: list those involved, compare what they own or cover pairwise, grade overlap, find missing ownership and routing ambiguity, decide keep, narrow, split, merge, or reject for each, and issue a continue or rework verdict with required edits. Use when a core agent, skill, or stack pack is proposed, one is split, merged, narrowed, or removed, or routing keeps picking two owners or none."
---
<!-- agentkit:generated from .ai/kit/core/skills/kit-role-audit/SKILL.md. Do not edit: change the source, then run `python .ai/kit/tools/agentkit.py sync`. Paths are relative to the project root. -->

# Audit Roles

## Use When
- `kit-agent-add`, `kit-skill-add`, or `kit-stack-add` submits a proposal for the kit's core, or a card, skill, or pack is being split, merged, narrowed, or removed.
- Routing repeatedly finds two owners for one task, or none.
- A department is added, removed, or has its coverage changed, or a rule for selecting an owner in [routing.md](.ai/kit/core/wiki/operating-model/routing.md) changes.

## Do Not Use When
- Picking an owner for one task → «Selection Procedure» in [routing.md](.ai/kit/core/wiki/operating-model/routing.md).
- Which kind of asset new guidance becomes, or which existing section a page goes in → «What To Add» in [agent-spec.md](.ai/kit/core/wiki/authoring/agent-spec.md) and «Placement» in [page-spec.md](.ai/kit/core/wiki/authoring/page-spec.md).

## Inputs
- The proposal, or the cards, skills, or packs under question, and the evidence that triggered the audit: sample tasks and where each was routed.
- The generated catalog `.ai/generated/catalog.md` and the profile's `[bindings.*]`.

## Steps
1. List the agents involved: the subject card, its `extends` base, every agent its `Does Not Own` names, and every card whose `Owns` or description shares a key noun with it (`rg` over core and project agents). For a skill, list the skills its arrows name, those whose arrows name it, those whose description shares a key noun with it, and the cards that list it; for a stack pack, the packs that cover the same stack or whose `applies_to` matches the same files.
2. For each agent, note its primary artifacts, decisions, outputs, and bound paths; for each skill, its triggers, steps, and outputs; for each pack, the stack and paths it covers.
3. Compare every pair and grade the overlap:

   | Grade | Meaning |
   |---|---|
   | none | Nothing shared |
   | handoff | A shared boundary that both sides route explicitly, cards via `Does Not Own`, skills via «Do Not Use When» |
   | partial | At least one artifact, decision, task, or stack claimed by both |
   | full | Everything one of them owns or covers is contained in the other |
4. Check missing ownership: each `Does Not Own` target exists, each handed-off concern has an owner, each evidence task has one or is covered by a skill in the table of «Selecting Skills» in [routing.md](.ai/kit/core/wiki/operating-model/routing.md), and each core skill is either on a card or in that table, not both.
5. Check routing: run «Selection Procedure» in [routing.md](.ai/kit/core/wiki/operating-model/routing.md) on each evidence task using only the descriptions; each must resolve to exactly one agent, or to a skill in that table. For a skill, match each evidence task against the descriptions and follow the arrows: it must end at exactly one skill and never return to one it left.
6. Check boundary violations: list each evidence task where a role acted outside its card.
7. Check a new or changed core card against the criteria under «What To Add» and the «Granularity Model» in [agent-spec.md](.ai/kit/core/wiki/authoring/agent-spec.md).
8. Judge the catalog as it stands with the proposal applied. After a removal, split, or merge, every task the old card, skill, or pack covered resolves to another one, or the proposal says why nobody needs it, and no arrow, `Skills` list, or link still names what is gone; otherwise that is a gap. Decide for each agent, skill, or pack that remains or is proposed:

   | Decision | When |
   |---|---|
   | keep | No partial or full overlap, and routing resolves uniquely |
   | narrow | Partial overlap that moving items to `Does Not Own`, or for a skill to «Do Not Use When», removes |
   | split | One card owns two surfaces that route to different tasks, or one skill or pack covers two that are never needed together |
   | merge | Full overlap, or two cards always selected together |
   | reject | The proposal owns nothing new, or another «What To Add» row fits |
9. Issue `continue` when every decision is keep and no gap or violation remains; otherwise issue `rework`.
10. For `rework`, list each required edit as: file, section, change, reason. Do not apply the edits; the requester does.

## Output
- An audit record: the agents, skills, or packs compared, the pairwise grade table, findings by type (overlap, gap, ambiguity, violation) with file references, and the decision for each.
- The verdict (`continue` or `rework`), the exact scope it approves, and the required edits.
