---
id: github-actions
title: GitHub Actions
kind: infra
applies_to: [".github/workflows/*.y*ml", ".github/actions/**"]
related: [docker, terraform, shell]
volatility: volatile
reviewed: 2026-12-23
sources: ["https://docs.github.com/en/actions", "https://docs.github.com/en/actions/reference/security/secure-use", "https://docs.github.com/en/actions/concepts/security/workflow-dependency-lockfiles", "https://docs.github.com/en/actions/how-tos/secure-your-work/lock-workflow-dependencies", "https://github.com/github/gh-actions-lock", "https://docs.github.com/en/actions/reference/security/securely-using-pull_request_target", "https://docs.github.com/en/actions/how-tos/administer/control-workflow-execution", "https://docs.github.com/en/actions/concepts/security/github_token", "https://docs.github.com/en/actions/reference/workflows-and-actions/metadata-syntax", "https://securitylab.github.com/resources/github-actions-preventing-pwn-requests/", "https://blog.github.com/changelog/", "https://github.com/actions/upload-artifact", "https://github.com/rhysd/actionlint"]
---

# GitHub Actions

## Detect
- Required status checks match job names; renaming a job or workflow can block merges until branch protection is updated.
- How actions are pinned: a lockfile (`.github/workflows/actions.lock`, which lists the workflows it covers), or the `uses:` style (full SHA with version comment, or tags); and update tooling (`.github/dependabot.yml` with `package-ecosystem: github-actions`, or Renovate).

## Conventions
- Declare `permissions:` at workflow level with the minimum (for example `contents: read`) and widen per job only where needed; the default `GITHUB_TOKEN` scope depends on repository settings.
- In a workflow the lockfile covers, keep tags in `uses:` and, after changing one, run `gh actions-lock <workflow file>` (the `github/gh-actions-lock` extension of the GitHub CLI); without a path the command also locks every workflow the lockfile does not cover yet, which is a change of its own. Never edit the lockfile by hand, and review the whole diff, since the command also rewrites `uses:` to the exact version. The lockfile pins every action to a commit, including the actions those actions use.
- In any other workflow, pin third-party actions to a full 40-character commit SHA with a version comment (`uses: owner/action@<sha> # v1.2.3`), because tags and branches can move. First-party `actions/*` may use a major tag when the project does. Pin a reusable workflow from another repository by SHA in both cases; a lockfile does not cover it.
- Never interpolate untrusted context (`github.event.pull_request.title`, `github.head_ref`, issue or comment bodies) into `run:`; pass it through `env:` and quote it (`"$TITLE"`).
- Authenticate to cloud providers with OIDC (`permissions: id-token: write`) instead of long-lived keys.
- `pull_request_target` and `workflow_run` run with base-repository secrets and a write-capable token: never check out or execute pull request code in them. Public repositories block `pull_request_target` by default (see «Version Notes»).
- Cancel superseded runs with `concurrency` (`group: ${{ github.workflow }}-${{ github.ref }}`, `cancel-in-progress: true`); never cancel in-progress deployments.
- Set `timeout-minutes` on jobs; the default is 360.
- Pin a versioned runner label (`ubuntu-24.04`) when the toolchain depends on the OS version; `*-latest` labels move to new images.

## Verify
- `actionlint` checks syntax, expressions, and embedded shell (with `shellcheck` when installed); run `zizmor` for security findings when available.
- Inspect real runs with `gh run list` and `gh run view <id> --log-failed`. Triggering runs (`gh workflow run`) has side effects such as deploys; get confirmation first.

## Pitfalls
- A `run:` step without explicit `shell` on Linux uses `bash -e {0}` (no `pipefail`); set `shell: bash` to get `-eo pipefail`. Windows runners default to `pwsh`.
- Events created with `GITHUB_TOKEN` do not start new workflow runs, except `workflow_dispatch` and `repository_dispatch`. A pull request opened or updated with it also creates runs, but they wait until a user with write access approves them; on GitHub Enterprise Server it creates none (as of 2026-12, per the `GITHUB_TOKEN` docs). Either way its required checks do not finish on their own: use a GitHub App installation token when runs must start by themselves.
- A workflow skipped by path, branch, or commit-message filters leaves its required checks pending; make required jobs always report.
- `schedule` runs only on the default branch, and scheduled workflows in public repositories are disabled after 60 days without repository activity.

## Version Notes
- Since 2026-12-02 GitHub blocks `pull_request_target` in public repositories unless an Actions policy (Settings → Actions → Policies) allows the event, for the whole repository or for named workflows. Private and internal repositories and GitHub Enterprise Server are not affected. Allowing it is a repository setting that the user decides (as of 2026-12, per the GitHub changelog and docs).
- Workflow lockfiles are generally available on github.com since 2026-10-28, and GitHub recommends them over pinning by SHA; GitHub Enterprise Server does not support them. The "Require lockfile" policy blocks every workflow it targets that the lockfile does not cover; `gh actions-lock --verify` in a required check catches a stale lockfile; it also fails on a workflow without an entry, so pass it the covered workflow files while the rest are not locked (as of 2026-12, per the GitHub changelog and docs and the extension's README).
- On github.com, `actions/upload-artifact` and `actions/download-artifact` v3 no longer work; use v4 or later, where uploading an existing artifact name in the same run fails unless overwriting is enabled. GitHub Enterprise Server does not support v4 and stays on v3 (as of 2026-12, per the GitHub changelog and the action's README).
- JavaScript actions declare their Node.js runtime in `runs.using`: `node24`. GitHub removed Node 20 from the runners of github.com and GHE.com on 2026-09-23, so move local actions off `node20` and upgrade third-party actions that still use it (as of 2026-12, per the GitHub changelog and the metadata syntax docs).
