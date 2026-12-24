---
name: kit-update
description: "Update the kit installed in a project: record the current version, clear local kit edits, run the updater against the upstream or a local path, read the migration notes between versions, apply the required overlay changes, then render and validate. Use when a newer kit release exists, a migration note or fix is needed, or the user asks to update the kit."
---
<!-- agentkit:generated from .ai/kit/core/skills/kit-update/SKILL.md. Do not edit: change the source, then run `python .ai/kit/tools/agentkit.py sync`. Paths are relative to the project root. -->

# Update Kit

## Use When
- A newer kit release exists, or a fix the project needs has shipped upstream.
- The user asks to update the kit.

## Do Not Use When
- The project has no `.ai/kit/` → `kit-install`.
- You are in the kit repository itself → `release-cut` for versioning.
- The project needs a kit change that has not shipped → `kit-upstream-propose`.

## Inputs
- The source: `evolution.upstream` in the profile, or a local kit checkout path.
- The target ref: the latest release by default, or a tag or branch the user names, per «Consumer Updates» in [versioning.md](.ai/kit/core/wiki/evolution/versioning.md).

## Steps
1. Read `.ai/kit/VERSION` and record it as the old version.
2. Start a task branch with `git-branch-start` from a clean working tree (`git status --short`), so the update lands as one reviewable change.
3. Run `agentkit.py check`. When it reports files edited, missing, or added inside `.ai/kit/`, stop: carry each edit and each added file into `.ai/project/` or to `kit-upstream-propose`, and restore the original kit file, or delete the added one, only after the user confirms.
4. Run `agentkit.py update`, adding `--from <source>` only for a source other than `evolution.upstream` and `--ref <tag-or-branch>` only when the user chose a version other than the latest release, per «Update» in [installation.md](.ai/kit/core/wiki/integration/installation.md). Record the version it reports installing. When it ends with `refusing to overwrite hand-written file`, the kit itself is updated: adopt each file named per «Adopt Existing Instructions» in installation.md before step 7. The kit is updated too when it reports `sync aborted`: steps 6 and 7 fix the errors it lists.
5. Read every CHANGELOG section the command prints and list each migration note per «Migration Notes» in versioning.md. Ask the user about every `profile:` line it prints: for a default that changes under a key the profile leaves unset, whether to keep the previous value with the line it names or adopt the new default; for a key the kit no longer reads, apply the Migration notes; for a key that still holds an old default, whether to adopt the new default as the line says (under `[policy]`, `[hosting]`, and `[docs]` by setting the new value, elsewhere by removing the key) or keep it on purpose. When it reports `.gitattributes` lines as missing, ask whether to add them per «Line Endings» in installation.md.
6. Apply the migration steps in the order «Migration Notes» in versioning.md sets, from the oldest version to the newest, editing `.ai/project/` only. Then `rg` the overlay for every renamed or removed name the notes list and fix any reference the steps missed.
7. Run `agentkit.py sync` to regenerate tool files for the new version, then `agentkit.py check`; fix every error in the overlay, never in `.ai/kit/`.
8. Run any verification the migration notes call for; when a note names a `commands.*` key that is empty, report the gap.
9. Commit with `git-commit`, then finish the unit per the **Review** and **Pull request** steps of «Required Order» in [request-lifecycle.md](.ai/kit/core/wiki/operating-model/request-lifecycle.md): the pull request into `policy.integration_branch` is part of the update, not an extra to ask about. With `hosting.platform = "none"`, the approved merge of «Scaling The Order» there takes its place.

## Output
- Old and new version, and the pull request number when the unit has one.
- Each migration note with the action taken, or the reason it was skipped.
- The `check` result and any kit defect routed to `kit-upstream-propose`.
