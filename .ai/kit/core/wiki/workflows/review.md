---
owns: "Review policy: which review gates a change needs, the review protocol, severity levels, dispositions, and the review output format"
volatility: evolving
reviewed: 2026-10-09
---

# Review

Lens-specific checklists live in the review skills (`code-review-perform`, `security-review-perform`, `accessibility-review-perform`); this page owns what is common to all lenses.

## When

- deciding which reviews a unit needs,
- performing or receiving a review.

## Route Away When

- what evidence the author must provide: [verification.md](verification.md),
- answering review comments on a pull request: «Review Feedback» in [issues-and-prs.md](issues-and-prs.md).

## Choosing Gates

`policy.review_gate` decides which review-ready changes go through the gates:

| Value | Changes that go through the gates |
|---|---|
| `all` | Every review-ready change |
| `non-trivial` (default) | Every review-ready change except a trivial one |
| `none` | None: no agent gate runs, the security and accessibility gates included. The only review is the project's own review of the pull request, if it has one; with `hosting.platform = "none"`, the user's approval of the merge («Scaling The Order» in [request-lifecycle.md](../operating-model/request-lifecycle.md)) |

Under every value, `none` included, a change in the kit repository that the `role-governor` row below matches still gets that gate: no other review checks the kit's structure.

For this gate, a trivial change is only one of:

- a typo or formatting fix that changes no meaning;
- a comment-only edit, unless a comment it touches is read by a tool, for example a lint or type suppression (`# noqa`, `eslint-disable`, `@ts-ignore`), a build tag (`//go:build`), a pragma, or a doctest;
- regenerated output reproduced from unchanged sources by an unchanged generator, never a lockfile or other output of dependency resolution.

Any other change is non-trivial, whatever its size.

A change that goes through the gates gets each gate whose row matches:

| The change… | Gate |
|---|---|
| Is review-ready code, configuration, or docs | `code-reviewer` |
| Touches a trust boundary: authentication, authorization, input parsing, secrets, cryptography, dependencies, data exposure | `security-reviewer` in addition |
| Changes user-facing UI | `accessibility-reviewer` in addition |
| Is a structural change to the kit's core, in the kit repository | `role-governor` in addition |

A structural change to the kit's core is one that:

- adds, removes, splits, or merges an agent, skill, stack pack, or wiki section (a folder under `core/wiki/`),
- adds, removes, or redefines a department, plane, layer, or asset type,
- gives an agent or skill a task or an artifact, takes one away, or moves one between them, for example through `Owns`, `Does Not Own`, a description, or an arrow in «Do Not Use When»,
- changes how an owner is selected, in [routing.md](../operating-model/routing.md),
- adds, changes, or removes an invariant («Rule Types» in [ssot.md](../principles/ssot.md)).

An edit that leaves who does what as it is, such as a step, a fact, or a version in an existing skill or pack, is not one. A verdict that `role-governor` gave on the proposal covers this gate once `code-reviewer` confirms that the change stays within the scope the verdict approved.

When a matching gate is skipped, the report names the gate and why: the `policy.review_gate` value, and for a trivial change which kind it is.

## Review Protocol

1. Review exact commit IDs or an exact diff, never a moving branch. Read and run a pull request from someone else's fork only per «Code From Someone Else's Fork» in [integrity.md](../principles/integrity.md). A check the user approved for it runs in a detached worktree of its own, made from the main checkout with `git worktree add --detach <worktree_root>/pr-<number>-review-<lens> <approved commit>`; `<lens>` is `code`, `security`, or `accessibility`, so that parallel reviews do not share one. Afterward, run `commands.worktree_teardown` in it if you ran `commands.worktree_setup` there, delete the folder per «Deletion» in [work-folders.md](work-folders.md), then run `git worktree prune`; do not use `git worktree remove`. Why: a check can leave a junction there, and Git on Windows can delete the files it points to (step 6 of `git-worktree-cleanup`).
2. Read the intent first (issue, plan, pull request body), then the diff.
3. Re-run the cheapest check that would expose the riskiest claim.
4. Judge against the change's intent and the owning rules; preferences never block.
5. The reviewer does not fix findings. The author fixes them in new commits, never by amending or rebasing the reviewed ones, and the reviewer re-reviews the new commits. Why: a disposition names commit IDs, and a rewritten commit gets a new one.

## Severity

| Level | Meaning |
|---|---|
| `blocker` | Wrong behavior, data loss, security exposure, broken build, or a rule violation that must not merge |
| `major` | Likely defect or missing required evidence |
| `minor` | Maintainability or clarity issue worth fixing now |
| `note` | Preference or suggestion; never blocks |

## Dispositions

- `approve` — no `blocker` or `major` findings remain; names the approved commit IDs.
- `rework` — at least one `blocker` or `major`; lists what must change.
- A reviewer that could not verify something says so instead of approving around it.

## Output Format

1. Findings, most severe first: severity, `file:line`, the concrete failure, and the expected fix direction.
2. Open questions and verification gaps.
3. Disposition with the reviewed commit IDs.
