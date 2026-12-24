<!-- agentkit:generated from .ai/kit/core/START.md, .ai/project/profile.toml. Do not edit: change the source, then run `python .ai/kit/tools/agentkit.py sync`. Paths are relative to the project root. -->

# Agent Start

This project uses agentkit: a shared wiki of rules, agent roles, skills, and stack packs. Read this once per session, classify the task, open only the smallest route below, and stop at the first page that owns your question. Do not read the whole wiki.

## Path Conventions

- Kit: read-only rules, roles, skills, and stack packs. Its root is shown in «This Project» (`.ai/kit/` in installed projects).
- Overlay `.ai/project/`: project-owned facts. `profile.toml` (parameters, commands, active roles, bindings), `agents/`, `skills/`, `wiki/`, `lessons.md`.
- Generated, never edit: `AGENTS.md`, `CLAUDE.md`, `.ai/generated/`, and the tool folders. Change the source, then run `agentkit.py sync`.
- Working records, not committed: `.ai/tasks/`.
- Paths in rendered agent files are relative to the project root.

## Where To Go

| You are about to… | Open |
|---|---|
| Work on one unit dispatched to you as a rendered agent | «Role Protocol» in [delegation.md](.ai/kit/core/wiki/operating-model/delegation.md), unless your card already holds it; instead of the request lifecycle and routing rows |
| Handle any request from start to report | [request-lifecycle.md](.ai/kit/core/wiki/operating-model/request-lifecycle.md) |
| Choose who does the work | [routing.md](.ai/kit/core/wiki/operating-model/routing.md), then `.ai/generated/catalog.md` |
| Act as an owner, delegate, or hand off | [delegation.md](.ai/kit/core/wiki/operating-model/delegation.md), [handoff-contract.md](.ai/kit/core/wiki/operating-model/handoff-contract.md) |
| Plan non-trivial work | [planning.md](.ai/kit/core/wiki/workflows/planning.md) |
| Decide how much a change may touch | [change-scope.md](.ai/kit/core/wiki/workflows/change-scope.md) |
| Run several units or agents at the same time, or one step that may not fit in memory | [concurrency.md](.ai/kit/core/wiki/operating-model/concurrency.md) |
| Add a dependency, change a public interface, or migrate data | [code-changes.md](.ai/kit/core/wiki/workflows/code-changes.md) |
| Start a unit (worktree, task branch) or commit | [git-workflow.md](.ai/kit/core/wiki/workflows/git-workflow.md) |
| Open or handle an issue or pull request | [issues-and-prs.md](.ai/kit/core/wiki/workflows/issues-and-prs.md) |
| Verify a change | [verification.md](.ai/kit/core/wiki/workflows/verification.md) |
| Review a change | [review.md](.ai/kit/core/wiki/workflows/review.md) |
| Change human-facing docs | [documentation.md](.ai/kit/core/wiki/workflows/documentation.md) |
| Translate text into another language | [translation.md](.ai/kit/core/wiki/workflows/translation.md) |
| Release, promote the integration branch to the release branch, or urgently fix a released version | [release.md](.ai/kit/core/wiki/workflows/release.md) |
| Edit agent docs (kit or overlay) | [authoring/README.md](.ai/kit/core/wiki/authoring/README.md) |
| Store a fact, lesson, or decision | [memory-policy.md](.ai/kit/core/wiki/operating-model/memory-policy.md) |
| Keep the kit current, or adopt outside guidance | [evolution/README.md](.ai/kit/core/wiki/evolution/README.md) |
| Install, update, or configure the kit | [integration/README.md](.ai/kit/core/wiki/integration/README.md) |
| Anything else | [wiki/README.md](.ai/kit/core/wiki/README.md) |

Skills and their triggers are listed in `.ai/generated/catalog.md`; run one when its trigger matches instead of improvising the procedure. When your tool's skill list leaves out some or all descriptions, match the task against the triggers under «Skills» there before you start.

## Stop First

Each line's full rule lives on the linked page.

- Never fake success; never claim a check you did not run — [integrity.md](.ai/kit/core/wiki/principles/integrity.md)
- Stop when the request is impossible; pause for scope expansion or a decision the user owns — [integrity.md](.ai/kit/core/wiki/principles/integrity.md)
- Change only what the request needs, and remove what your change left unused — [change-scope.md](.ai/kit/core/wiki/workflows/change-scope.md)
- Confirm before destructive, irreversible, or outward-facing actions — [integrity.md](.ai/kit/core/wiki/principles/integrity.md)
- Each unit: issue first, its own task branch (in its own worktree when units run at the same time) from the integration branch, pull request back into it; an urgent fix uses the release branch instead, and a stacked unit starts from the branch it builds on — [request-lifecycle.md](.ai/kit/core/wiki/operating-model/request-lifecycle.md)
- Never commit directly to a protected branch — [git-workflow.md](.ai/kit/core/wiki/workflows/git-workflow.md)
- One fact, one owner: link instead of copying; never edit generated or kit files — [ssot.md](.ai/kit/core/wiki/principles/ssot.md)
- Read narrowly, do not reread what you already have unless it changed, and answer with the smallest complete result — [context-budget.md](.ai/kit/core/wiki/operating-model/context-budget.md)
- Report to the user in the language set by `project.language` — [handoff-contract.md](.ai/kit/core/wiki/operating-model/handoff-contract.md)

## This Project

- Project: **Mu3Library_ForUnity** — Reusable Unity UPM packages (Addressables, Base, DI, Input System, Localization, Notifications, Steam, URP, Watermelon Game) that external Unity projects install through Git URLs; the tools generate the Unity projects that exercise them from the configs in tools/unity-projects.
- Kit: version 2.0.0, `.ai/kit/` (read-only here). CLI: `python .ai/kit/tools/agentkit.py <sync|check|capacity|freshness|excerpt|stamp|new|update>`
- Overlay: `.ai/project/` · Owners and skills: `.ai/generated/catalog.md` · Project wiki: `.ai/project/wiki/README.md` · Lessons: `.ai/project/lessons.md`
- Human-facing language: `ko`

### Project Rules

An entry that starts with `Replaces «<Section>» in <page>.md:` replaces, in this project, the rules of that core section it contradicts, including their summary lines in «Stop First», per «Layers and Precedence» in [ssot.md](.ai/kit/core/wiki/principles/ssot.md).

- Behavior lands in the packages under packages/; the projects generated from tools/unity-projects only consume and exercise them (.ai/project/wiki/overview.md).
- No breaking change to a package's public API unless the request asks for it.
- Verify package code with commands.build, which runs the Unity Editor CLI; never substitute dotnet build on the generated .csproj files.
- Test each feature's intent, role, and common usages; do not hunt situations no real use has shown, nor file a reviewer's hypothetical as a follow-up (.ai/project/lessons.md).
- README.md and CHANGELOG.md have ko and ja copies at docs/readme/README.{ko,ja}.md and docs/changelog/CHANGELOG.{ko,ja}.md; a unit changes only the English source, and each release unit brings all four copies up to their sources as a whole («Localized Copies» in .ai/project/wiki/package-release.md).
- Replaces «Worktrees» in git-workflow.md: a unit's worktree folder is <worktree_root>/<short-name> of the session's checkout, such as .worktrees/n430 for issue #430, not the branch name, to keep paths short (.ai/project/wiki/overview.md).
- Replaces «Cleanup» in git-workflow.md: a Claude app worktree (.claude/worktrees/<name>) that holds a unit's branch belongs to the app, so cleanup keeps it and moves it to the session's own branch instead of removing it (.ai/project/wiki/overview.md).
- Replaces «Project Wiki» in project-overlay.md: the project wiki keeps no feature map (wiki/features.md), by the user's decision of 2026-11-21 (#568). The packages' only user interface is editor tooling: MultiplayerDebuggerWindow and the Mu3Library/Update Package menu, whose MenuItem attributes give their paths; the abstract Mu3Window, whose menu a consuming project's subclass sets; and the window drawers, created as assets from Mu3Library/Editor Window/Window Drawers. No agent command opens any of it, so a map would cost an update in every unit that changes it for little gain.

### Commands

| Key | Command |
|---|---|
| `commands.build` | `bash ./compile-unity.sh changed` |
| `commands.test` | `bash ./test-unity.sh changed` |
| `commands.test_playmode` | `bash ./test-unity.sh changed --platform playmode` |
| `commands.test_tools` | `PYTHONPATH=tools/cli/src python -m unittest discover -s tools/cli/tests` |

Not available (report the gap, do not guess): `install`, `lint`, `format`, `typecheck`, `e2e`, `run`, `worktree_setup`, `worktree_teardown`

### Parameters

| Key | Value |
|---|---|
| `policy.integration_branch` | develop |
| `policy.release_branch` | main |
| `policy.protected_branches` | develop, main |
| `policy.issue_first` | true |
| `policy.worktrees` | false |
| `policy.worktree_root` | .worktrees |
| `policy.work_root` | env:MU3_WORK_ROOT |
| `policy.max_parallel_units` | 0 |
| `policy.branch_pattern` | <type>/<scope>-<summary> |
| `policy.commit_convention` | conventional |
| `policy.commit_language` | — |
| `policy.review_gate` | non-trivial |
| `hosting.platform` | github |
| `hosting.ci` | false |
| `hosting.area_labels` | base, urp, watermelon, notifications, inputsystem, localization, addressables, di, steam, agents, tooling |
| `docs.readme` | README.md |
| `docs.changelog` | CHANGELOG.md |
| `docs.source_locale` | en |
| `docs.specs_dir` | docs/specs |
| `docs.adr_dir` | docs/adr |
| `docs.glossary` | .ai/project/wiki/glossary.md |
| `release.tag_pattern` | v{version} |
| `release.packages` | base, urp, watermelon, notifications, inputsystem, localization, addressables, di, steam |
| `evolution.upstream` | https://github.com/doqltl179/ai-agents |
| `evolution.propose_upstream` | false |
