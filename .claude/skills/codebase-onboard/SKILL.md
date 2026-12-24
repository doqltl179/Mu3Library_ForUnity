---
name: codebase-onboard
description: "Map an unfamiliar codebase quickly while reading narrowly: entry points, build and test commands, directory map, architecture, and conventions; propose values for .ai/project/profile.toml (commands, policy, hosting, docs, release, bindings, stacks) and draft .ai/project/wiki/overview.md and, for a project with navigable screens, the feature map. Use when the kit is newly installed in a project, or work starts in a codebase or area that no project doc describes."
---
<!-- agentkit:generated from .ai/kit/core/skills/codebase-onboard/SKILL.md. Do not edit: change the source, then run `python .ai/kit/tools/agentkit.py sync`. Paths are relative to the project root. -->

# Onboard To A Codebase

## Use When
- The kit was just installed and `.ai/project/profile.toml` still has empty `commands.*`, no `[policy]` values, no bindings, or no active stacks.
- `.ai/project/wiki/overview.md` is missing or contradicts the code.
- The project's user interface has navigable screens, windows, or scenes and `.ai/project/wiki/features.md` is missing; when the profile and `overview.md` are already in place, draft only the feature map (steps 1, 5, 10, and 11).
- Work starts in a repository area no project doc describes.

## Do Not Use When
- Installing or updating the kit files → `kit-install` or `kit-update`.
- Diagnosing one specific failure → `bug-diagnose`.
- A detected language or framework has no stack pack → `kit-stack-add` in the kit repository; in an installed project, step 4 of «Promotion» in [memory-policy.md](.ai/kit/core/wiki/operating-model/memory-policy.md).

## Inputs
- Repository access and the request that triggered onboarding.
- The current `.ai/project/profile.toml`, if any, and the [profile template](.ai/kit/core/templates/project/profile.toml) for what each key means.

## Steps
1. Read narrowly per [context-budget.md](.ai/kit/core/wiki/operating-model/context-budget.md): list before opening, read manifests and docs before source, and stop reading a file once the needed fact is found.
2. Inventory the tree by weight: `git ls-files | cut -d/ -f1-2 | sort | uniq -c | sort -rn | head -40`. Read `docs.readme` and any contributing guide.
3. Identify stacks from manifests and lockfiles (for example `package.json`, `pyproject.toml`, `go.mod`, `Cargo.toml`, `*.csproj`, `build.gradle`, `Package.swift`) and from the CI configuration.
4. Derive each `commands.*` candidate from evidence only: manifest scripts, task-runner targets, CI job steps, and README instructions. Run each candidate that only builds, tests, or checks the working copy, and record the result per «Evidence Format» in [verification.md](.ai/kit/core/wiki/workflows/verification.md). Never run deploy, publish, or data-changing commands. Leave a key empty when no evidence exists.
5. Find the entry points: main functions, server bootstraps, app manifests, route registrations, CLI definitions, and package export roots.
6. Sketch the architecture: top-level components, how they communicate (calls, HTTP, queues, shared database), where data persists, and which external services they use. Back each edge with a file reference.
7. Record observed conventions: layering, naming, error handling, test layout, and branch and commit style from `git log --oneline -30`.
8. Derive `[policy]`, `[hosting]`, `[docs]`, and `[release]` candidates, each with its evidence:
   - `policy.integration_branch`, `policy.release_branch`, `policy.protected_branches`: from the remote's default branch (the `HEAD branch` line of `git remote show origin`) and the long-lived branches in `git branch -r`. When one long-lived branch is regularly merged into another (`git log --merges --oneline -20 origin/<branch>`), propose the merged branch as the integration branch and the receiving branch as the release branch; otherwise both are the default branch. Protect each of them.
   - `policy.commit_convention`: `conventional` when the subjects in step 7 follow `<type>(<scope>): <subject>`, otherwise `none`.
   - `hosting.platform`: `github` when the remote URL is on GitHub, otherwise `none`. `hosting.ci`: `true` when CI configuration exists, such as `.github/workflows/`.
   - `docs.changelog`, `docs.specs_dir`, `docs.adr_dir`, `docs.glossary`: only files and directories that already exist; leave a key empty otherwise.
   - `release.tag_pattern`: from the newest version tags (`git fetch origin --tags`, then `git tag --list --sort=-creatordate | head -20`), with `{version}` in place of the number: `{version}` for `1.4.0`. Propose it only when it differs from the default in the profile template. Tags that name a package, such as `core/v1.4.0`, give that package's `tag_pattern` in a `release.packages` entry instead. When the tags have several forms, ask the user which one the next release uses.
   - `policy.issue_first` and `policy.worktrees` are the user's decision: ask, with the evidence that bears on it (an issue tracker in use, the setup cost per worktree per «Worktrees» in [git-workflow.md](.ai/kit/core/wiki/workflows/git-workflow.md)), and never infer them.
9. Map each major path to an owner per «Selection Procedure» in [routing.md](.ai/kit/core/wiki/operating-model/routing.md), and derive `bindings.<agent>` paths and stacks, `stacks.active`, and `agents.enabled`.
10. Write the draft `.ai/project/wiki/overview.md`: purpose, the responsibility of each major directory, architecture, entry points, conventions, and unknowns, citing a file path for each claim. Link the manifests and the profile for commands and file lists instead of copying them, per rule 7 of «Rules» in [ssot.md](.ai/kit/core/wiki/principles/ssot.md). When the project's user interface has navigable screens, windows, or scenes, also draft the feature map per «Project Wiki» in [project-overlay.md](.ai/kit/core/wiki/integration/project-overlay.md), taking its screens and features from the route, screen, or scene definitions and citing the file that defines each; this skill runs no app (step 4), so mark every reach step unverified.
11. Present the proposed profile values with their evidence, the drafted pages, and the questions from step 8, and wait for the user's confirmation before writing them. After they are applied, run `agentkit.py sync`, then `agentkit.py check`, and fix every error in `.ai/project/`.

## Output
- Proposed profile values (`project.*`, `commands.*`, `policy.*`, `hosting.*`, `docs.*`, `release.*`, `bindings.*`, `stacks.active`, `agents.enabled`), each with its evidence, and the user's answers on `policy.issue_first` and `policy.worktrees`.
- The draft `.ai/project/wiki/overview.md`, and the draft feature map when step 10 wrote one.
- Unknowns, and commands left empty or unverified.
