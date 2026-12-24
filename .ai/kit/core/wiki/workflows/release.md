---
owns: "Project release policy: what a release unit is, its scope (whole repository or separately versioned packages), finding the previous release or telling that there is none, promotion from the integration branch to the release branch, urgent fixes and merging them back, version numbers, changelog finalization, tags and notes, and publishing"
volatility: evolving
reviewed: 2026-10-09
---

# Release

Releases of the project the kit is installed in. Kit releases follow [versioning.md](../evolution/versioning.md).

## When

- the user asks for a release, a version bump, a tag, or publication,
- a released version needs a fix before the next release, or the release branch holds a commit the integration branch lacks.

## Route Away When

- the procedure: the `release-cut` skill,
- branch rules: [git-workflow.md](git-workflow.md).

## Release Unit

- A release is its own unit, started only by an explicit request. Finishing a feature never implies releasing it.
- The version commit is made on a task branch like any other change, in its own worktree when «Worktrees» in [git-workflow.md](git-workflow.md) gives the unit one, and merged into the integration branch through a pull request.
- When `policy.release_branch` equals `policy.integration_branch`, tag that merged commit.
- When they differ, promote: open a pull request from the integration branch into the release branch, and after it merges tag the resulting commit on the release branch.
- A release that changes no file has no version commit, and needs no issue, task branch, or pull request for one: the project keeps no changelog, and its version lives only in tags or its version files already declare the version. The verified head of the integration branch takes the place of the merged version commit. When the release branch already contains that head, there is nothing to promote either: tag the head of the release branch.
- Before a release other than an urgent fix starts, the integration branch holds every commit of the release branch, per the check in «Merge Back».

## Previous Release

A release continues from the previous one: its version follows that one's number, and its scope starts at that one's tag.

1. Complete the clone: `git fetch origin --tags`, adding `--unshallow` when `git rev-parse --is-shallow-repository` prints `true`. A tag rejected with `would clobber existing tag` was moved on the remote: go on when it is not a version tag, otherwise ask the user which commit is right. When `origin/<release_branch>` or `origin/<integration_branch>` is still missing although the remote has that branch, the clone follows a single branch: run `git remote set-branches origin '*'` and fetch again. Why: with commits or tags missing, the commands below and the check in «Merge Back» print a wrong answer instead of an error.
2. Find the tag for the repository, or for each package in scope: `git describe --tags --abbrev=0 --match '<glob>' origin/<release_branch>`, where `<glob>` is `release.tag_pattern`, or the package's `tag_pattern`, with `{version}` replaced by `[0-9]*`. Read it from the release branch, where «Release Unit» puts it: when the two branches differ, the integration branch may not contain the tagged commit.
3. Compare it with the newest version tag in `git tag --list --sort=-creatordate`, leaving out the tags that fit the `tag_pattern` of another package in `release.packages`. The first row that fits decides:

| What there is | What to do |
|---|---|
| The tag from step 2 is the newest version tag | It is the previous release. |
| The newest version tag fits the pattern, but step 2 found an older one or none | The release branch does not contain the newest tag. Ask the user which release this one continues from, and use its tag. |
| The newest version tag has another form, such as `1.4.0` where the pattern is `v{version}` | Ask the user what the tag stands for. When it belongs to something this release does not cover, leave out the tags of that form and compare again. When the pattern is wrong, correct it in the profile as a unit of its own («Ordering Rules» in [concurrency.md](../operating-model/concurrency.md)), then start the release again. When the project changes the form with this release, keep the pattern and use the newest tag of the old form that covers the repository or the package; when none does, go on to the next row. |
| No version tag covers the repository or the package, but there is a trace of an earlier release: a released section in the changelog, a release on the hosting platform, or a published package | Ask the user to confirm that version and the commit it was made from. Use the commit in place of the tag. |
| None of these | This is the first release. |

A first release ships everything on the integration branch or, for a package, everything under its path. Its version is the one the version files declare; when none does, or it is a placeholder such as `0.0.0`, propose `0.1.0`, or `1.0.0` when the project is already used in production or others depend on its public interface. Get the user's decision on the version before going on.

## Release Scope

- By default a release covers the whole repository: one version, one tag from `release.tag_pattern`, and one changelog (`docs.changelog`) when the project keeps one per «Changelog» in [documentation.md](documentation.md).
- When `release.packages` lists packages, each is versioned separately with its own `version_file`, `changelog`, and `tag_pattern` (for example `core/v{version}`). A release names the packages it covers; a package with no change since its last tag is left out.
- One release unit may cover several packages; each gets its own version and tag, and its own changelog section when it keeps a changelog.

## Promotion

- A promotion pull request carries everything merged into the integration branch since the last promotion; its body lists the included pull requests and, when the project keeps a changelog, the changelog section.
- Open one only on request, when no unit planned for the release is still open and the integration branch's head is verified: CI passed on it, or with `hosting.ci = false` the full verification (every relevant `commands.*`) passed on a fresh checkout of it, with the results in the promotion pull request body.
- Merge a promotion with a merge commit, never by squash or rebase. Why: squash and rebase give the released changes new commit IDs, so the next release lists them again and the next promotion can conflict. After it merges, run `git fetch origin`; `git merge-base --is-ancestor <promoted commit> origin/<release_branch>` then succeeds, where `<promoted commit>` is the integration branch's head that was promoted. When it fails, do «Merge Back» before the next release, and leave the commits this promotion released out of that release: its commit list still shows them once.
- Promotion without a version bump is allowed when the project does not version its releases; the rest of this page still applies.
- With `hosting.platform = "none"` there is no promotion pull request: under the same conditions, after the user approves the merge and the push, switch the main checkout to the release branch and bring it up to date (`git pull --ff-only` when it has a remote), merge the integration branch into it with `git merge --no-ff`, put in the merge commit body what the promotion pull request body would hold, push the release branch when it has a remote, and switch back to the integration branch.

## Urgent Fixes

An urgent fix is one a released version needs before the next promotion can bring it. It exists only when the release branch differs from the integration branch. Whether the fix cannot wait is the user's decision: get it before starting.

- The fix is a release unit of its own. Cut its task branch from `origin/<release_branch>`, and open its pull request into the release branch. Why: the integration branch may hold work that is not ready to ship.
- The branch carries only the fix, its tests and docs, and, when the project versions its releases, the version bump and the changelog section for that version.
- After it merges, tag the resulting commit on the release branch per «Tags And Notes», then do «Merge Back» as a second unit under the same issue, whose pull request alone carries the closing keyword. Clean up both task branches after that: until then, the integration branch lacks the fix.
- With `hosting.platform = "none"`, merge the task branch into the release branch the way «Promotion» merges the integration branch there, after the same approval.

## Merge Back

Bring a commit that only the release branch holds into the integration branch. Why: until then, new work starts without it, and the next promotion can conflict. To find such commits:

```bash
git fetch origin
git log --oneline --no-merges origin/<integration_branch>..origin/<release_branch>
```

`--no-merges` leaves out the merge commits of earlier promotions, which only the release branch holds. When the command lists anything:

1. Cut a task branch from `origin/<integration_branch>` and run `git merge --no-ff origin/<release_branch>` on it; settle conflicts with `git-conflict-resolve`, then verify.
2. Open its pull request into the integration branch and merge it with a merge commit, for the reason in «Promotion». With `hosting.platform = "none"`, merge it like any unit. The command above then lists nothing.

When a listed commit reverts work that a promotion shipped, the merge back removes that work from the integration branch too: ask the user first whether it should stay there. When it should, revert that commit on the merge back's task branch before opening its pull request.

## Version Numbers

- Use the scheme the project already uses; default to Semantic Versioning: breaking change → major, new backward-compatible feature → minor, fix → patch.
- Before 1.0.0, breaking changes bump the minor version.
- Every version file the project keeps (package manifests, version constants; for packages, each `version_file` in scope) changes in the same commit.

## Changelog Finalization

- Apply this section to each changelog in scope that the project keeps per «Changelog» in documentation.md; skip it when there is none.
- Move `## [Unreleased]` entries under `## [<version>] - <YYYY-MM-DD>`, leaving an empty Unreleased section.
- Check that every merged user-visible change since the previous release has an entry; missing entries matter more than polished wording. For a first release, entries that say what the project offers are enough.
- Breaking changes and migration steps appear first, except in the kit's own `CHANGELOG.md` in the kit repository, which keeps the order of «Changelog Format» in [versioning.md](../evolution/versioning.md).

## Tags And Notes

- Tag names come from `release.tag_pattern` (default `v{version}`), or from each package's `tag_pattern`. Use annotated tags.
- Release notes summarize the changelog section for that version or, without a changelog, the pull requests merged since the previous tag (the units' merge commits, with `hosting.platform = "none"`; since the first commit for a first release); do not invent content beyond that source.

## Publishing

- Pushing tags, creating hosted releases, and publishing packages are outward actions: confirm with the user before each, per [integrity.md](../principles/integrity.md).
- After publishing, verify the release is visible and installable where that can be checked.
