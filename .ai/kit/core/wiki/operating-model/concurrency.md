---
owns: "Whether units may run at the same time and how many: read and write scope analysis, ordering rules, stacked units, machine capacity, the node budget, and fan-in"
volatility: evolving
reviewed: 2026-10-09
---

# Concurrency

Running units at the same time saves time only when they cannot corrupt each other's inputs and the machine can carry them. This page owns both checks; `work-decompose` applies them when splitting a request.

## When

- a request splits into two or more units,
- starting a unit on the branch of one that has not merged yet,
- deciding how many units or subagents to run at once on this machine,
- one unit alone may need more memory than this machine has free.

## Route Away When

- how one owner runs and hands off: [delegation.md](delegation.md),
- splitting the request itself: the `work-decompose` skill.

## Scope Analysis

Before ordering units, record two sets for each one:

- **Write set**: every file, document, and shared resource the unit changes, including generated output its source edits cause, and mutable resources it uses (database, port, build cache, device).
- **Read set**: every file and document whose content the unit relies on: rule pages, profile, glossary, specs, decision records, shared contracts and types, and code it calls or imitates.

Read sets are the ones agents underestimate. When unsure whether a unit relies on something another unit changes, count it as a read. A dispatched unit receives its read set in the packet's `Read set` («Read Set» in [handoff-contract.md](handoff-contract.md)).

## Ordering Rules

| Relation between units A and B | Rule |
|---|---|
| A and B write the same thing | Never at the same time: order them, or merge them into one unit |
| A writes what B reads | B waits until A is merged, and B's worktree is cut after that (or stacked on A's branch, «Stacked Units»). B never works from a half-finished version |
| Each writes what the other reads | A cycle: merge the units, or re-split so every shared item has one writer that runs first |
| Neither | Independent: may run at the same time, within «Capacity» |

Example: unit `q` edits document `a`; units `w` and `e` read `a`. Run `q` first; start `w` and `e` after `q` merges (together, if they are independent of each other).

- A change to what agents themselves follow (kit pages, profile, glossary, shared specs) is read by every later unit: schedule it first and alone.
- Also order units that would race on one external resource (the same database, port, emulator, or deployment target), even when their files differ.
- Units that run at the same time each get their own worktree and task branch per «Worktrees» in [git-workflow.md](../workflows/git-workflow.md), so independent units never share a working tree.

## Stacked Units

A unit may start on the task branch of a unit that has not merged yet, its predecessor, instead of waiting for that merge. `<predecessor>` is that branch: `origin/<branch>` once all its commits are pushed, the local branch until then.

- Stack on one predecessor, only once its commits are verified, and never on an urgent fix, whose pull request targets another branch. A unit that needs two unmerged units waits until one of them merged.
- Cut the task branch from `<predecessor>` instead of the integration branch, always in a worktree of its own: the predecessor is still open. From then on, never rewrite the predecessor's commits, pushed or not: the stacked branch keeps the old ones.
- Until the predecessor merged, `<predecessor>` takes the place of `origin/<base>` wherever the unit's range is compared («Unit Range» in [git-workflow.md](../workflows/git-workflow.md)) or the base is brought in. Why: commits taken directly from the integration branch would count as this unit's. When the unit conflicts with the integration branch, bring that into the predecessor first, then the predecessor into the unit.
- Both pull requests target the integration branch. Open the predecessor's first; «Pull Request Body» in [issues-and-prs.md](../workflows/issues-and-prs.md) says what the two bodies record. Until both are open, the merge order stands in the plan's `Depends on` column or, without a plan, in the report. With `hosting.platform = "none"`, name the order when asking for the approval of a merge.
- Merge the predecessor with a merge commit, never by squash or rebase; where the repository allows no merge commits, wait for the merge instead of stacking. Why: squash and rebase give its commits new IDs while the stacked branch keeps the old ones, so the stacked pull request shows them again and can conflict with them.
- Once the predecessor merged, the unit is an ordinary one. When it was squashed or rebased after all, first merge the predecessor's last commit into the unit (its local branch or, when that is gone, the commit ID that `git rev-parse FETCH_HEAD` prints right after `git fetch origin refs/pull/<number>/head`; the next fetch overwrites `FETCH_HEAD`), then `origin/<base>`, and keep the predecessor's branch until both are in. The old commits stay in the unit's `git log`; judge its range by `git diff` from then on.

## Capacity

Every concurrent unit starts local processes: language servers, builds, test runners, dev servers, emulators, containers. Running more than the machine holds causes memory exhaustion, swapping, killed processes, and failures that look like code defects.

1. Before running units at the same time, run `agentkit.py capacity`. It reports CPU cores, total and available memory, free disk, and a recommended number of concurrent units per cost class from the tables below. Each worktree's dependencies and caches also take disk; see «Worktrees» in [git-workflow.md](../workflows/git-workflow.md).
2. Classify each unit by its heaviest step.
3. Run at most the smallest of: the recommendation for the heaviest class among the ready units, `policy.max_parallel_units` when it is above 0, and the node budget.
4. Re-check before each new wave. When memory pressure appears (swapping, killed processes, builds suddenly much slower), finish running units before starting more, and lower the limit.
5. When capacity cannot be measured, run `heavy` units one at a time and at most two `standard` units together.
6. A unit whose measured need is above the memory available now does not start as it is. An earlier run of the same step measures it: its peak use, or, when it ran alone and was killed for lack of memory, more than was available then. Split the unit with `work-decompose` into parts that each fit, start, and finish on their own, handing results on through files; a part that needs what another part holds in memory is still the same unit. When it cannot be split, stop and report the need and the available memory: which programs to close is the user's decision. When only the class figure below suggests that a unit does not fit, that is an estimate: follow what `agentkit.py capacity` prints for the class.

<!-- agentkit:table capacity -->
| Cost class | Memory per unit (GB) | Units per CPU core | Typical work |
|---|---|---|---|
| `light` | 0.5 | 1 | Docs, configuration, small scripts; no builds or test runs |
| `standard` | 2 | 0.5 | Code changes with a language server, unit tests, linters |
| `heavy` | 6 | 0.25 | Full builds, game engines, mobile emulators, browser end-to-end tests, containers |

Memory kept free for the operating system, the editor, and the main session:

<!-- agentkit:table capacity-reserve -->
| Setting | Value |
|---|---|
| `reserve_fraction` | 0.25 |
| `reserve_min_gb` | 2 |

The reserve is the larger of the two: a fraction of total memory or the minimum. Units run by remote or cloud agents use no local memory, but rate limits and cost still bound them through «Node Budget».

## Node Budget

- `orchestrator` sets a maximum number of units and of concurrent units in the plan before dispatching, recording the capacity result it used.
- A unit needs a distinct deliverable and a reason it cannot merge into a neighbor. No speculative, duplicate, or exploratory fan-out.
- Only `orchestrator` adds units; it re-checks the budget when it does.

## Fan-In

1. Each unit returns focused commits and evidence in its own pull request into the integration branch; the gates «Choosing Gates» in [review.md](../workflows/review.md) selects for it approve the exact commit IDs.
2. Pull requests merge in dependency order. A dependent unit's worktree is cut after its predecessors merged, or stacked on a predecessor's branch («Stacked Units»).
3. When units must be verified together before merging, `release-manager` combines the approved branches in dependency order on one temporary branch and stops on any conflict it cannot resolve from both sides' stated intent; the plan's named owner runs combined verification there, and the same gates review it.
4. A dependent unit becomes ready only after its predecessors are merged, or a stacked one after its predecessor's commits are verified.
5. Right before a unit merges, with its predecessors merged, whoever merges it runs `agentkit.py stamp --check` on the stamps its return lists, in a checkout of the up-to-date integration branch. A `changed` stamp means another unit replaced what this one relied on: the unit's owner checks its result against the current version before the merge, sequenced by `orchestrator`.

With `hosting.platform = "none"`, each unit returns through its approved merge per «Scaling The Order» in [request-lifecycle.md](request-lifecycle.md) instead of a pull request, in the same dependency order.
