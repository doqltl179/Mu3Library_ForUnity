---
owns: "How an owner is run (subagent dispatch or role adoption) and the role protocol every owner follows"
volatility: evolving
reviewed: 2026-10-09
---

# Delegation

Every rendered agent file links here. This page owns the protocol that is the same for every role, so cards only state what is specific to them.

## When

- acting as, or dispatching, an owner.

## Route Away When

- choosing the owner: [routing.md](routing.md),
- the packet passed between owners: [handoff-contract.md](handoff-contract.md),
- whether and how many units run at the same time, and fan-in: [concurrency.md](concurrency.md).

## Running An Owner

The first matching row applies.

| Tool capability | How to run the owner |
|---|---|
| The owner is `orchestrator` | Run it in the main session: sequencing units, gates, and closeout needs the user's decisions and approvals and every unit's state, and the user works with the main session. A dispatched orchestrator returns its unit plan and packets instead of dispatching, even where the tool lets a subagent dispatch («Tool Notes» in [tool-adapters.md](../integration/tool-adapters.md)) |
| The tool supports subagents and a rendered agent exists | Dispatch the subagent with a handoff packet; keep the main session as coordinator |
| No subagents, or the owner is not rendered | Adopt the role: read its card, then follow this protocol in the main session |

Dispatch costs tokens and coordination. Use it when the unit is independent, large, or benefits from a fresh context; adopt the role for small units.

Never run an owner as a fork of this conversation, even where the tool can fork: a fork keeps this session's prompt instead of the card, so the card's tool and model limits do not apply to it, and whether it saves anything turns on judgment calls (the session's length, the unit's length, the model). A fresh subagent receives what this session already read through its packet's `Read set`. «Tool Notes» in [tool-adapters.md](../integration/tool-adapters.md) says how a project turns forks off.

## Role Protocol

1. Start from what you have. Dispatched as a rendered agent, you work one unit under this protocol, not the request lifecycle or, unless you are `orchestrator`, routing, and your card with its «Project Binding» is your prompt: do not open it, nor `AGENTS.md` when its text is already in your context and the packet does not list it under May open. Adopting a role, read its card and «Project Binding» (paths, stack packs, notes). Read the bound stack packs before editing, unless you already have them.
2. Work from the packet's `Read set`: do not open what it lists as received or already loaded, and open a May open entry only for the part it names. Check its stamps once, in one `agentkit.py stamp --check` call on the checkout you work in: reread only the parts you rely on whose stamp is `changed`, find the page that now owns a `missing` one, and report both. Before a hard-to-reverse decision (a release, data, a public interface) rests on an outside fact from an excerpt marked `overdue` or `volatile`, check it against that file's `sources`, and report it as an open question when you cannot.
3. Stay inside `Owns` and the bound paths. When work falls under `Does Not Own`, stop that part and hand it off with a packet; do not do it "just this once".
4. Sync the docs your change affects, and run the card's `Domain Checks`, when it has them, and the verification the change needs before reporting.
5. Leave quality gates to the quality plane; «Never Fake Success» in [integrity.md](../principles/integrity.md) owns the ban on approving your own work.
6. Report in the shape of [handoff-contract.md](handoff-contract.md), including anything you could not do and, in `Read set`, the stamps of files outside your write set that your result rests on.
7. Do not create further units unless you are `orchestrator`, nor dispatch other owners unless you are `orchestrator` in the main session; report newly found scope instead. A dispatched `orchestrator` returns its unit plan and packets («Running An Owner» in [delegation.md](delegation.md)).
