---
name: code-review-perform
description: "Review exact commits or an exact diff against its stated intent for correctness, regressions, compatibility, maintainability, test adequacy, and doc sync, then report findings and an approve or rework disposition. Use when a unit is implemented and verified and needs the code review gate, or the user asks for a review of a pull request, branch, or commit range."
---
<!-- agentkit:generated from .ai/kit/core/skills/code-review-perform/SKILL.md. Do not edit: change the source, then run `python .ai/kit/tools/agentkit.py sync`. Paths are relative to the project root. -->

# Perform Code Review

## Use When
- A unit is committed and verified, and its plan or the orchestrator assigns the code review gate.
- The user asks for a review of a pull request, branch, or commit range.

## Do Not Use When
- The change crosses a trust boundary → also run `security-review-perform`; this skill does not cover the security lens.
- The change alters a user interface → also run `accessibility-review-perform`.
- Fixing the findings → the unit's execution owner. Answering review comments received on a pull request → `github-pr-review-respond`.

## Inputs
- The commit range or pull request to review, and its base.
- The intent: linked issue, plan file, or spec, with acceptance criteria.
- The author's verification evidence.

## Steps
1. Apply «Review Protocol» in [review.md](.ai/kit/core/wiki/workflows/review.md) throughout.
2. Pin the target to exact commit IDs. For a unit or a pull request, compare as «Unit Range» in [git-workflow.md](.ai/kit/core/wiki/workflows/git-workflow.md) says: `git fetch origin`, then `git rev-parse origin/<base> <head>`; a pull request's `<head>` and `<base>` come from `gh pr view <number> --json headRefOid,baseRefName`, and someone else's fork is fetched and read without a checkout per «Pull Requests From Forks» in [issues-and-prs.md](.ai/kit/core/wiki/workflows/issues-and-prs.md). For a stacked unit whose predecessor has not merged, `<predecessor>` takes the place of `origin/<base>` («Stacked Units» in [concurrency.md](.ai/kit/core/wiki/operating-model/concurrency.md)). Record the two IDs, use them for `<base>` and `<head>` from here on, and list the commits: `git log --oneline <base>..<head>`. Never review a branch name that can move.
3. Read the intent and acceptance criteria before the diff, so every finding is judged against what was asked.
4. Read the diff: `git diff --stat <base>...<head>`, then each file in full. Open callers and contracts of any changed function whose use is not visible in the diff.
5. Name the riskiest claim (the change most likely to be wrong and costly) and run the cheapest check that would expose it, choosing from `commands.test`, `commands.typecheck`, `commands.lint`, or `commands.build`. Record it per «Evidence Format» in [verification.md](.ai/kit/core/wiki/workflows/verification.md); if it cannot run, follow «When Verification Cannot Run» on the same page. On a pull request from someone else's fork, «Code From Someone Else's Fork» in [integrity.md](.ai/kit/core/wiki/principles/integrity.md) decides whether a check runs.
6. Walk «Checklist» below. Record each finding with file, line, the concrete failure, and its level per «Severity» in review.md.
7. Write the report per «Output Format» and choose the disposition per «Dispositions», both in review.md.
8. Post to the pull request only when the user or the dispatch packet asks: write the report to a temporary file, then `gh pr review <number> --request-changes|--approve|--comment --body-file <file>`. When the account that runs `gh` opened the pull request (`gh api user --jq .login` equals `gh pr view <number> --json author --jq .author.login`), use `--comment` for either disposition and state the disposition in the first line of the report: GitHub does not let authors approve their own pull requests ([Reviewing proposed changes](https://docs.github.com/en/pull-requests/how-tos/review-pull-requests/reviewing-proposed-changes-in-a-pull-request)).

## Checklist
- Correctness: each acceptance criterion is met; empty, null, boundary, concurrent, and error paths behave as intended.
- Regression: behavior outside the intent is unchanged; removed or renamed symbols have no remaining users (`rg` the name).
- Compatibility: changes to public APIs, CLI flags, config keys, file formats, persisted data, and wire protocols meet «Compatibility» in [code-changes.md](.ai/kit/core/wiki/workflows/code-changes.md).
- Code-change rules: added or upgraded dependencies, migrations, and generated files meet «Dependencies», «Schema And Data Migrations», and «Generated Code» in code-changes.md.
- Scope: the diff meets every rule in [change-scope.md](.ai/kit/core/wiki/workflows/change-scope.md).
- Maintainability: the change fits the project's documented conventions (stack packs, project rules, contributing guide), citing the rule for each finding, and fits existing patterns; a marked workaround copied into new code without the user decision that «Edit Boundaries» in [change-scope.md](.ai/kit/core/wiki/workflows/change-scope.md) requires is a finding; names state what things do and use the project's terms per [domain-terms.md](.ai/kit/core/wiki/workflows/domain-terms.md); no duplicated logic or unreachable code.
- Structure of the kit's core, in the kit repository: a structural change («Choosing Gates» in review.md) stays within the scope that the cited `role-governor` verdict approved; without a verdict, report the gate as open.
- Tests: new behavior and fixed bugs have tests that fail without the change; no skipped tests, loosened assertions, or mocked-away failures per «Never Fake Success» in [integrity.md](.ai/kit/core/wiki/principles/integrity.md).
- Doc sync: owning docs changed with the behavior per «Doc Sync Rule» in [documentation.md](.ai/kit/core/wiki/workflows/documentation.md), and so did the changelog when the project keeps one per «Changelog» on the same page.
- Evidence: every verification claim by the author is backed by a quoted command and result from this change, and a UI change by the evidence «Evidence Format» in [verification.md](.ai/kit/core/wiki/workflows/verification.md) asks for each changed state, or by the fallback that the UI row of «Verification By Change Type» there names.

## Output
- The report per «Output Format», naming the reviewed commit IDs and the disposition.
- The pull request review URL, when posted.
