---
name: github-issue-create
description: "Open a GitHub issue with the gh CLI, in the current repository or in another one it is given: search for duplicates first, write the body from the required fields, apply existing labels, and mark it blocked when it depends on unfinished work. Use when a defect, request, or leftover task needs a tracked record on GitHub."
---
<!-- agentkit:generated from .ai/kit/core/skills/github-issue-create/SKILL.md. Do not edit: change the source, then run `python .ai/kit/tools/agentkit.py sync`. Paths are relative to the project root. -->

# Create Issue

## Use When
- A defect, feature request, or task needs a tracked record.
- Out-of-scope work found during a task must become an issue per «Leftovers Become Issues» in [issues-and-prs.md](.ai/kit/core/wiki/workflows/issues-and-prs.md).

## Do Not Use When
- `hosting.platform` is not `"github"` → list the item in the task report instead.
- Reviewing, relabeling, or closing existing issues → `github-issue-triage`.

## Inputs
- The target repository as `<owner>/<repo>`, with `<host>/` before it when it is not on github.com, only when the issue belongs in another repository than the current one, such as a proposal from `kit-upstream-propose`.
- What is wrong or wanted, and the evidence: reproduction steps, command output, paths, links.
- Related issues and pull requests, and the blocking issue if any.

## Steps
1. Run «Platform Preflight» in [issues-and-prs.md](.ai/kit/core/wiki/workflows/issues-and-prs.md). With a target repository, add `--repo <target>` to every `gh issue` and `gh label` command below. Why: without it, `gh` searches and files in the current repository.
2. Search for duplicates with at least two distinct keyword sets: `gh issue list --state all --search "<keywords>" --limit 30`. Read each candidate: `gh issue view <number>`.
3. If an open issue already covers it, add only the new facts as a comment (`gh issue comment <number> --body-file <file>`), report that number, and stop. If a closed issue covers it, link it in the new body.
4. Compose the title and body per «Issue Body» in issues-and-prs.md, in `project.language`. An item that still needs a requirements specification does not wait for it: write the issue per «Specifications» in [documentation.md](.ai/kit/core/wiki/workflows/documentation.md), and `requirements-spec-write` follows. Redact secrets from quoted output per «Secrets And Sensitive Data» in [integrity.md](.ai/kit/core/wiki/principles/integrity.md). Write the body to a temporary file.
5. Choose labels per «Labels» from those the repository has: `gh label list --limit 100`. When «Labels» says to propose a label first, create the issue without it and carry the proposal into the output. In a target repository, propose and create no label, use none for `hosting.area_labels`, which names this project's areas, and leave all labels out when `gh repo view <target> --json viewerPermission` prints `READ`: setting one needs at least the triage role there. Name what is missing in the output, for its maintainers.
6. If the work cannot start until other work lands, mark it per «Blocked Issues».
7. Create the issue: `gh issue create --title "<title>" --body-file <file>` plus one `--label <name>` per label.
8. Confirm it: `gh issue view <number> --json number,url,labels`.

## Output
- The issue number and URL, its labels, any label proposal for the user, and its blocked state; or the existing issue that was commented on instead.
- The duplicates found and how each was handled.
