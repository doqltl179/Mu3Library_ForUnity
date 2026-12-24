---
name: kit-upstream-propose
description: "Propose a kit change from an installed project to the upstream kit repository: confirm the change is generic, check it is not already fixed upstream, strip project details and secrets, and file an issue or pull request with evidence, the intended owning file, and an impact class. Never edits `.ai/kit/` locally. Use when the user asks for it, or `evolution.propose_upstream` is true and a core rule, skill, card, or pack is wrong, missing, or outdated for every project, not just this one."
---
<!-- agentkit:generated from .ai/kit/core/skills/kit-upstream-propose/SKILL.md. Do not edit: change the source, then run `python .ai/kit/tools/agentkit.py sync`. Paths are relative to the project root. -->

# Propose Upstream Change

## Use When
- The user asks to propose a kit change upstream.
- `evolution.propose_upstream` is true, and a file under `.ai/kit/` is wrong, missing a case, or outdated with a fix that holds for every project, or a project lesson or local page turns out to be generic, per «Promotion» in [memory-policy.md](.ai/kit/core/wiki/operating-model/memory-policy.md).

## Do Not Use When
- The change is specific to this project → `kit-lesson-capture`, or `kit-page-add` in `.ai/project/wiki/`.
- You are working in the kit repository itself → the owning `kit-*` skill directly.
- The fix has shipped upstream → `kit-update`.
- The user did not ask and `evolution.propose_upstream` is false → name the candidate in the report, per «Promotion» in memory-policy.md.

## Inputs
- The problem and its evidence: the task, the failure or correction, and the `check` output when relevant.
- `evolution.upstream` from the profile, and `.ai/kit/VERSION`.

## Steps
1. Confirm the change is generic: it must hold without this project's stack, paths, team, or domain. If not, stop and route it to the overlay.
2. Get the kit repository's name: `gh repo view <evolution.upstream> --json nameWithOwner --jq .nameWithOwner` prints `<owner>/<repo>`, which is `<upstream>` below; put `<host>/` before it when upstream is not on github.com. When the key is empty, for which `gh repo view` would print the current repository, or the command fails, skip the search, and say so in the record that step 8 then saves offline. Search upstream for an existing issue, pull request, or CHANGELOG entry covering the change: `gh issue list --repo <upstream> --state all --search "<terms>"`, and `gh pr list` with the same options. When an open one matches, the proposal becomes a comment on it carrying the new evidence. When a merged pull request or a CHANGELOG entry already makes the change, stop and report that. Link any other closed match in the proposal.
3. Name the intended owning file and section in the kit, using its path from the kit root, and its rule type per «Rule Types» in [ssot.md](.ai/kit/core/wiki/principles/ssot.md).
4. Classify the impact per «Impact Classes» in [change-intake.md](.ai/kit/core/wiki/evolution/change-intake.md).
5. Strip project names, paths, code, internal URLs, and people; replace them with a generic example. Remove secrets per «Secrets And Sensitive Data» in [integrity.md](.ai/kit/core/wiki/principles/integrity.md).
6. Write the proposal as an intake record per «Intake Record» in change-intake.md, in an issue body that also meets «Issue Body» in [issues-and-prs.md](.ai/kit/core/wiki/workflows/issues-and-prs.md). Include the sanitized evidence, the owning file and section, the proposed text, the rule type, and `.ai/kit/VERSION`. Write the proposed kit text in English per [agent-first-writing.md](.ai/kit/core/wiki/principles/agent-first-writing.md).
7. Show the user the final text and target repository; post only after they confirm, per «Confirm Before Irreversible Or Outward Actions» in integrity.md.
8. Post the text as confirmed: an issue, or the comment from step 2, with `github-issue-create`, giving it `<upstream>` as the target repository and the label `intake` that «Intake Record» names, or a pull request from a separate kit checkout with `github-pr-create`. When `hosting.platform` is `none` or upstream is unreachable, record it offline as «Intake Record» directs and hand it to the user.
9. Leave `.ai/kit/` untouched. When the project needs relief now, add a workaround in `.ai/project/` that does not contradict a core invariant, and link the proposal from it.

## Output
- The issue or pull request URL (or the saved proposal path), the owning file, and the impact class.
- Any interim overlay workaround and where it lives.
