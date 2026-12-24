---
owns: "Installing, adopting, updating, and removing the kit in a project, the resulting layout, and the folder to start a session in"
volatility: evolving
reviewed: 2026-10-09
---

# Installation

## When

- adding the kit to a project, or a project already has hand-written agent instruction files,
- updating or removing the kit,
- starting an AI tool in an installed project from a script, a CI job, or a subfolder.

## Route Away When

- the guided procedure: the `kit-install` and `kit-update` skills,
- configuring the overlay after installing: [project-overlay.md](project-overlay.md).

## Requirements

- Python 3.11 or newer on the machine that runs `agentkit.py` (standard library only).
- Git, and the `gh` CLI when `hosting.platform` is `github`.

## Install

From a checkout of the kit repository:

```bash
python tools/agentkit.py install <project-dir> --tools claude,codex,copilot
```

This copies the kit payload (`core/`, `tools/agentkit.py`, `VERSION`, `CHANGELOG.md`, `LICENSE`) into `<project>/.ai/kit/` with an integrity manifest, creates `.ai/project/` from templates with a minimal profile (only the keys the project sets; every other key takes the kit default), adds `.ai/tasks/` and the worktree root (`policy.worktree_root`) to `.gitignore`, applies «Editor Settings» and «Line Endings», and runs `sync`. Exit code 0 means ready; 2 means installed but hand-written instruction files block generation and need «Adopt Existing Instructions»; 1 means an error. Commit `.ai/kit/`, `.ai/project/`, `.ai/generated/`, and the generated entry and tool files, so every collaborator and hosted agent sees the same setup.

On a hosted repository, apply the settings in «Repository Settings» in [issues-and-prs.md](../workflows/issues-and-prs.md) after the user confirms them. When the project runs CI (`hosting.ci`), propose adding `python .ai/kit/tools/agentkit.py check` to it so a hand-edited generated file, a local kit edit, or a broken link fails the build, and add it after the user confirms. Without CI, `check` is part of the verification run before every pull request.

The kit is copied, not linked as a Git submodule: tools load instruction files found in subdirectories they read, so a nested kit repository's own entry files would leak into the project's sessions.

## Resulting Layout

```text
<project>/
  AGENTS.md, CLAUDE.md, …      generated entry files
  .claude/ .codex/ .agents/ .github/…   generated tool files (see tool-adapters.md)
  .ai/kit/                     the kit, read-only
  .ai/project/                 the overlay, owned by the project
  .ai/generated/               catalog and manifest, generated
  .ai/tasks/                   plans, idea records, and the issue board, not committed
  .worktrees/                  unit worktrees («Worktrees» in git-workflow.md), not committed
```

## Start At The Project Root

Start an AI tool in the project root, the folder that holds the generated `AGENTS.md`; in a unit's worktree, that is the worktree's root. A script or CI job changes to that folder before it runs `claude -p`. Why: the paths in the generated agent files are relative to the root, and Claude Code started in a subfolder leaves `AGENTS.md` out until the user approves the import, which `claude -p` cannot ask for («Tool Notes» in [tool-adapters.md](tool-adapters.md)).

When a Claude Code session has to start in a subfolder:

1. Start an interactive terminal session there once and choose «Yes, allow external imports»; «No» is preselected. Later `claude -p` runs then need no further approval.
2. To undo a «No», open `/config` in a session started in the subfolder, select «External CLAUDE.md includes», choose «Yes, allow external imports», and start a new session: the one you changed it in still runs without `AGENTS.md`.
3. Run `claude -p "<prompt>" --add-dir <project root>`, with the prompt before the option, which otherwise takes the prompt as another folder. Without the option, the default permissions refuse to read the kit's pages, which lie outside the subfolder. The option does not replace the approval.

## Editor Settings

Agent files must stay UTF-8 without a byte-order mark: a BOM before the opening `---` breaks frontmatter parsing in several tools. `agentkit.py` reads files with or without a BOM, but editors write one when `.editorconfig` sets `charset = utf-8-bom`, which is common in Unity, .NET, and Windows repositories. When the project's `.editorconfig` does, `install` appends a section that sets `charset = utf-8` for `.ai/**` and the generated agent files, and `check` warns while that section is missing. Later sections override earlier ones, so keep it at the end ([EditorConfig specification](https://spec.editorconfig.org/)).

## Line Endings

`agentkit.py` writes the kit, the overlay, and the generated agent files with LF on every platform. A checkout that converts line endings, such as one with `core.autocrlf=true`, holds text files that have no `eol` attribute with CRLF. Every file `agentkit.py` rewrites there, which on `update` is every kit file, gets a new size, so `git status` lists it as modified while `git diff` stays empty. `install` therefore appends a section to `.gitattributes` that checks the paths of «Editor Settings» out with `text=auto eol=lf`, writing only the lines the file lacks; `text=auto` leaves binary files untouched. `update` never writes `.gitattributes`, a project file: it prints the lines the file lacks, for the project to add at its end. A later matching line overrides an earlier one ([gitattributes](https://git-scm.com/docs/gitattributes)), so the section must come after the project's own lines. To give a file under these paths other attributes, such as CRLF for a `.cmd` script under `.claude/`, add a line after the section instead of deleting one of its lines: `update` reports a deleted line as missing, and adding it back at the end would override the project's line.

The section does not rewrite files a clone already holds with CRLF. Run this once in each clone and worktree to check them out again with LF. It touches only tracked files whose attributes ask for LF, skips files marked `assume-unchanged` or `skip-worktree` (a `git ls-files -v` tag other than `H`), and skips files whose content differs from the index, so uncommitted edits stay:

```bash
git -c core.quotePath=false ls-files -v --eol | grep '^H .*w/crlf.*eol=lf' | cut -f2 |
  while IFS= read -r f; do
    [ "$(git hash-object -- "$f")" = "$(git rev-parse -q --verify ":$f")" ] && rm -f -- "$f" && git checkout -- "$f"
  done
```

Files that an `update` rewrote before the section existed already hold LF, but `git status` lists them until they are staged, although `git diff` is empty; staging them records no change. `git ls-files --eol <path>` shows a file's line endings in the index (`i/`) and the working tree (`w/`), and its attributes.

## Adopt Existing Instructions

Instruction files the kit did not generate keep being loaded by the tools next to the kit's files. Two cases need adoption:

- `sync` refuses to overwrite a hand-written file at a generated path (`AGENTS.md`, `CLAUDE.md`, a tool file), also when it replaced a file `sync` had generated; `sync`, install, and update then exit with code 2, update after it replaced `.ai/kit/`. A file counts as hand-written when it holds text but not the `agentkit:generated` mark. A skill's supporting files are rendered without the mark: at a path `sync` has not generated before, one that differs from what `sync` would write counts as hand-written, and after that the skill's `SKILL.md` decides. `.ai/generated/manifest.json` lists the paths `sync` generated; when it cannot be read, `sync` and `check` stop with an error that says how to restore it. Files that Python, an operating system, or an editor leaves in a skill's folder, such as `__pycache__/`, are neither rendered nor reported. When the profile no longer renders that path, `sync` keeps the hand-written file and reports it as in the next case.
- `sync` and `check` report an unmanaged instruction file elsewhere (for example path-scoped instructions, prompt files, or slash commands); the scanned locations are in «Unmanaged Instruction Files» in [tool-adapters.md](tool-adapters.md).

For each file:

1. Sort its content: rules the kit already owns (drop them), project rules that depart from a core policy (record each as a `project.guardrails` replacement per «Layers and Precedence» in [ssot.md](../principles/ssot.md)), project facts and parameters (move to `.ai/project/profile.toml` or `.ai/project/wiki/`), and rules that would help every project (keep them in the overlay, then follow step 4 of «Promotion» in [memory-policy.md](../operating-model/memory-policy.md)).
2. Show the user what will be dropped and get confirmation before deleting the file.
3. Run `sync` again. A file that stays on purpose goes into `tools.keep_unmanaged` with a note in the project wiki saying why.

## Update

From the project root:

```bash
python .ai/kit/tools/agentkit.py update [--from <kit-repo-url-or-path>] [--ref <tag-or-branch>]
```

- Without `--from`, the source is `evolution.upstream` from the profile.
- From a git URL without `--ref`, the update installs the latest release tag (`vX.Y.Z`), never an unreleased branch; it stops when the source has no release tag. Pass `--ref` to choose a tag or branch explicitly.
- From a local checkout, the update copies that checkout as it is; check out the wanted version there first (`--ref` is refused).

The update refuses to run when files in `.ai/kit/` were edited, removed, or added locally, replaces `.ai/kit/`, prints the «Line Endings» lines `.gitattributes` lacks, prints the profile keys the new defaults affect («Profile» in [project-overlay.md](project-overlay.md)), prints the changelog since the installed version, oldest version first, and runs `sync`. Apply every migration step it prints, in the order «Migration Notes» in [versioning.md](../evolution/versioning.md) sets.

## Remove

Removing the kit is a unit like any other. Confirm the list of what goes with the user first, then:

1. Finish the other open units and clean them up with `git-worktree-cleanup`, and settle with the user what is still needed from `.ai/tasks/`. Why first: step 3 deletes the skill, and step 2 stops ignoring these folders.
2. Take out the lines the installation added to the project's own files, and no others. Find them by their text: a line the project added itself because `update` asked for it stands outside the agentkit comment, and a later project line may stand under it.
   - `.gitignore`: `.ai/tasks/`, `<policy.worktree_root>/`, and the comment `# agentkit working records and per-unit worktrees`.
   - `.gitattributes`: each `<path> text=auto eol=lf` line for a path of «Line Endings», and the comment that starts with `# agentkit:`.
   - `.editorconfig`, when «Editor Settings» added a section: its two comment lines, the first starting with `# agentkit:`, its `[{.ai/**,…}]` header, and `charset = utf-8` below it.
   - CI: the step that runs `agentkit.py check`, when the project added it.
3. Delete every file listed in `.ai/generated/manifest.json`, then `.ai/generated/` and `.ai/kit/`. The rest of this unit still follows the kit: read its pages and skills from the main checkout, or with `git show <integration_branch>:<path>` when the unit has no worktree.
4. Decide whether `.ai/project/` stays as plain project documentation.

After this unit merges, no skill is left to clean it up, so read step 6 of `git-worktree-cleanup` and the section it links before the merge. Then remove the unit's own worktree as that step says, bring the main checkout up to date (`git switch <integration_branch>`, `git pull --ff-only`), and only then delete its branch with `git branch -d <branch>`, which refuses while the main checkout lacks the merge.
