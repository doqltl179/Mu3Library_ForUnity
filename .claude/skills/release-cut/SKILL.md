---
name: release-cut
description: "Cut a requested release: confirm scope, choose the version, finalize the changelog, bump version files, commit, promote to a separate release branch, tag with release notes, and publish only after explicit confirmation. Use when the user or an approved plan asks to release the work merged into the integration branch, or the user decided that an urgent fix must ship."
---
<!-- agentkit:generated from .ai/kit/core/skills/release-cut/SKILL.md. Do not edit: change the source, then run `python .ai/kit/tools/agentkit.py sync`. Paths are relative to the project root. -->

# Cut Release

## Use When
- The user or an approved plan explicitly asks for a release, and the work to ship is merged into `policy.integration_branch`.
- The user decided that an urgent fix must ship.

## Do Not Use When
- No release was requested → report release readiness instead of releasing.
- Adding an Unreleased changelog entry for one change → «Changelog» in [documentation.md](.ai/kit/core/wiki/workflows/documentation.md).
- CI is failing on the branch the release starts from (`policy.integration_branch`, or `policy.release_branch` for an urgent fix) → `ci-failure-triage` first.
- `policy.release_branch` differs from the integration branch and does not exist yet → create it first per «Repository Settings» in [issues-and-prs.md](.ai/kit/core/wiki/workflows/issues-and-prs.md), or with `hosting.platform = "none"` the same way after the user confirms.

## Inputs
- The release request and its scope: included work and target channels.
- `policy.release_branch`, `policy.protected_branches`, `docs.changelog`, `commands.build`, and `commands.test` from the profile.
- `release.tag_pattern`, or the `release.packages` entry of each package in scope, from the profile.

## Steps
1. Confirm the release was requested and its scope fits «Release Unit» in [release.md](.ai/kit/core/wiki/workflows/release.md). If either is unclear, stop and ask. An urgent fix follows «Urgent Fixes» there: its task branch and pull request take the place of steps 2, 5, and 9, and in step 3 only the fix ships.
2. Run «Preflight» in [git-workflow.md](.ai/kit/core/wiki/workflows/git-workflow.md) in the main checkout, and complete the clone per step 1 of «Previous Release» in release.md. Confirm the integration head is verified per «Promotion» in release.md: the latest CI run passed (with `hosting.platform = "github"`, `gh run list --branch <integration_branch> --limit 1`; otherwise the project's CI shows it), or with `hosting.ci = false` the full verification passed on a fresh checkout of it. When `policy.release_branch` differs, also run the check in «Merge Back» in release.md; when it lists a commit, finish that merge back first, then confirm the new integration head.
3. Fix the scope per «Release Scope» in release.md. For each package in scope, or the repository as a whole, find the previous release per «Previous Release» there, which also says how to tell a first release, and list what ships (`git log --oneline <previous-tag>..origin/<integration_branch> -- <package path>`, for a first release without `<previous-tag>..`). When it keeps a changelog per «Changelog» in [documentation.md](.ai/kit/core/wiki/workflows/documentation.md), also list its Unreleased section and flag the changes that «Changelog Finalization» in release.md wants an entry for and that have none.
4. Choose each version in scope per «Version Numbers» in release.md, or for a first release per «Previous Release» there.
5. Start the version unit per «Release Unit» in release.md: its issue (when `policy.issue_first` is on and `hosting.platform` is not `"none"`), then its task branch with `git-branch-start`. When that section says that the release has no version commit, skip steps 5 to 8, since step 2 verified the same commit, and do only the promotion of step 9, unless that section says there is nothing to promote.
6. Finalize each changelog in scope per «Changelog Finalization» in release.md; skip this step when the project keeps none.
7. Bump every version declaration: find them with `rg -n "<current-version>" .`, and change only the project's own version fields, never dependency versions.
8. Run `commands.build` and `commands.test` and record results per «Evidence Format» in [verification.md](.ai/kit/core/wiki/workflows/verification.md). Stop on any failure.
9. Commit. With `hosting.platform = "github"`, open the pull request into the integration branch with `github-pr-create`, and wait until it merges; when `policy.release_branch` differs, open the promotion pull request per «Promotion» in release.md (`gh pr create --base <release_branch> --head <integration_branch>`), whose body asks for a merge commit, wait until it merges, and confirm it was merged that way with the check there. With `"none"`, merge the version branch into the integration branch per «Scaling The Order» in [request-lifecycle.md](.ai/kit/core/wiki/operating-model/request-lifecycle.md); when `policy.release_branch` differs, promote per «Promotion» in release.md.
10. Draft the tag and release notes per «Tags And Notes» in release.md for the commit on `policy.release_branch` that «Release Unit» there says to tag. Create the annotated tag locally: `git tag -a <tag> <commit> --cleanup=verbatim -F <notes-file>`; the default cleanup deletes lines starting with `#`, such as the notes' Markdown headings.
11. Show the user the version, tag, commit ID, notes, and publish targets, and get explicit confirmation per «Confirm Before Irreversible Or Outward Actions» in [integrity.md](.ai/kit/core/wiki/principles/integrity.md). Approval covers only the actions shown.
12. After confirmation, push the tag (`git push origin <tag>`) and publish per «Publishing» in release.md. Verify the result, for example `gh release view <tag>` with `hosting.platform = "github"`, or `git ls-remote --tags origin <tag>` with `"none"`.

## Output
- The version, tag, release commit ID, and finalized changelog section.
- The release URL and published artifacts, or the step where the release stopped and what it awaits.
