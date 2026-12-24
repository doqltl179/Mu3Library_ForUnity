---
name: git-branch-start
description: "Start a unit's workspace: run the preflight in the main checkout, then create the unit's own worktree and task branch from the freshly fetched integration branch (or, with worktrees off and no other unit running at the same time, cut the branch in place), named from the unit's issue when it has one, stopping on any unexpected repository state. Use when a unit is about to change tracked files and has no worktree or task branch yet."
---
<!-- agentkit:generated from .ai/kit/core/skills/git-branch-start/SKILL.md. Do not edit: change the source, then run `python .ai/kit/tools/agentkit.py sync`. Paths are relative to the project root. -->

# Start Unit Worktree

## Use When
- A bounded unit is about to change tracked files and has no worktree or task branch yet.
- Its issue exists, or `policy.issue_first` is off or `hosting.platform` is `none`.

## Do Not Use When
- The unit has no issue yet, `policy.issue_first` is on, and `hosting.platform` is not `"none"` → `github-issue-create` first.
- A worktree for this unit already exists → work inside it; record work with `git-commit`.
- The task branch exists but lags its base → `git-conflict-resolve`.
- The work is not yet one bounded unit → `work-decompose` first.

## Inputs
- The unit's issue number and title, or a one-line goal when it has no issue, and its branch `<type>` per «Branch Policy» in [git-workflow.md](.ai/kit/core/wiki/workflows/git-workflow.md).
- Whether the unit runs at the same time as another unit, from the plan or the dispatch packet; «Worktrees» in [git-workflow.md](.ai/kit/core/wiki/workflows/git-workflow.md) decides whether it needs a worktree.
- Whether the unit is an urgent fix («Urgent Fixes» in [release.md](.ai/kit/core/wiki/workflows/release.md)): steps 4 and 5 then create its branch from `origin/<release_branch>` instead of `origin/<integration_branch>`.
- Whether the unit is stacked on one that has not merged yet, from the plan or the dispatch packet («Stacked Units» in [concurrency.md](.ai/kit/core/wiki/operating-model/concurrency.md)): it then needs a worktree, and step 4 creates its branch from `<predecessor>` instead of `origin/<integration_branch>`.
- From the profile: `policy.integration_branch`, `policy.release_branch`, `policy.worktrees`, `policy.worktree_root`, `policy.branch_pattern`, `policy.protected_branches`.

## Steps
1. In the main checkout, run «Preflight» in [git-workflow.md](.ai/kit/core/wiki/workflows/git-workflow.md). When `git remote` prints nothing, «Without A Remote» there says what replaces the `origin` commands here and in steps 3 to 5. If anything is unexpected, stop per «Stop Conditions» and report the exact output; do not stash, reset, or discard work this task did not create.
2. Compose the branch name from `policy.branch_pattern` per «Branch Policy», using the issue title, or the goal when there is no issue, for the summary.
3. Confirm the name is free: `git branch --list <name>` and `git ls-remote --heads origin <name>` print nothing; when the unit needs a worktree, `git worktree list` shows no worktree at the target path. Otherwise stop and ask whether it belongs to this unit.
4. When the unit needs a worktree, first confirm that `git -C <main checkout> branch --show-current` prints `<integration_branch>` (the main checkout is the first entry of `git worktree list`), and that `<worktree_root>` is ignored by Git (`git check-ignore <worktree_root>/`; keep the trailing slash, or a directory-only pattern such as `.worktrees/` does not match before the folder exists); if either fails, stop and report before creating anything. Then create the worktree per «Worktrees»: `git worktree add --no-track -b <name> <worktree_root>/<name-with-slashes-as-dashes> origin/<integration_branch>`.
5. Otherwise, first confirm `git worktree list` shows no worktree under `<worktree_root>`; if one does, another unit may still be open: stop and ask the user. Then cut the branch in place: `git switch -c <name> --no-track origin/<integration_branch>`.
6. Move into the new workspace for every later command. In a worktree, run `commands.worktree_setup` there when it is set; then run `commands.install` when it is set.
7. Confirm `git branch --show-current` prints `<name>` and `git status --short` prints nothing.

## Output
- The worktree path (or "in place"), the task branch name, the issue number when the unit has one, and the commit it starts from (`git rev-parse --short HEAD`), with the predecessor of a stacked unit.
- Any preflight finding that stopped or changed the procedure.
