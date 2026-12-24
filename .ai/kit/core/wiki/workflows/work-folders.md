---
owns: "Folders a unit makes for its own run and throws away afterward: where they go, their names, the record of them, how they are deleted, and clearing the links in any folder on Windows before it is deleted"
volatility: evolving
reviewed: 2026-10-09
---

# Work Folders

A work folder holds what a unit makes for its own run and throws away afterward: an engine mirror or cache, a disposable copy of the project, a tool's output or logs. The project's usual ignored build outputs and caches, and single temporary files such as a commit message, are not work folders.

## When

- before making a folder outside the checkout or a disposable copy of the project,
- before deleting a work folder or, on Windows, any folder that may hold links, such as a worktree.

## Route Away When

- branches, worktrees, and when a merged unit is cleaned up: [git-workflow.md](git-workflow.md),
- cleaning up a merged unit step by step: the `git-worktree-cleanup` skill.

## Location

- Keep it inside the unit's worktree, in a folder the project's `.gitignore` already ignores, when the work can run there: removing the worktree removes it.
- Otherwise put it at `<policy.work_root>/<project.name>/<unit>`: when it must lie outside the checkout, for example because of a path-length limit or because a tool must not see the repository, or when the unit has no worktree. `<unit>` is the unit's task branch with slashes as dashes. A project whose stack limits path length may give `<unit>` a shorter form in its overlay, derived from the task branch alone so cleanup can rebuild it. Work with no task branch, such as judging an idea, uses a short kebab-case name of the task and deletes its folder before its report.
- Never make a work folder directly in a shared location, such as a drive root, the home folder, or the system temp folder. Why: the path shows which unit owns the folder. Without that, neither cleanup nor the user can tell what may be deleted, and the folders pile up.

## Root

- `policy.work_root` is an absolute path, starts with `~` for the home folder, or is `env:NAME` for a root that differs per machine: the value of the environment variable `NAME` on this machine, read with the shell's own syntax (`$NAME` in a POSIX shell, `$env:NAME` in PowerShell). The root in use, from the key or from that variable, must be absolute or start with `~`; when it is relative, stop and ask the user. An `env:NAME` whose variable is unset or empty gives an empty root.
- When the root or `project.name` is empty, ask the user for the missing value before making a work folder there. Do not set the answer in the profile within the unit: a profile change is read by every later unit, so it runs first and alone («Ordering Rules» in [concurrency.md](../operating-model/concurrency.md)). Propose it as a follow-up per «Leftovers Become Issues» in [issues-and-prs.md](issues-and-prs.md), or, for work with no issue such as judging an idea, in the report.
- For a root that is empty because the variable of an `env:NAME` key is unset or empty, keep the key and propose in the report, not as an issue, that the user set that variable on this machine: the profile is shared by every machine, so a root that differs per machine cannot live in it. When the user says the variable is set but it reads empty, tell them that an agent host started before the variable was set may need a restart to see it.

## Names

- Each unit uses its own `<unit>` folder; units never share one. Every form of `<unit>`, a short form and the task name of work with no task branch included, must not end in `.` or a space, and must differ, ignoring letter case, from the `<unit>` of every other local or remote task branch.
- Check both before making the folder, listing the branches with `git for-each-ref --format='%(refname:lstrip=2)' refs/heads` and `git for-each-ref --format='%(refname:lstrip=3)' refs/remotes/origin`, skipping `HEAD` and this unit's own branch; when either fails, or when the path already exists and this unit did not make it, stop and ask the user.
- Why: on Windows, PowerShell and cmd drop a trailing `.` or space when they make a folder while Git Bash keeps it, so one path names different folders in different shells; Windows and macOS file systems usually ignore letter case; and units with the same `<unit>` would share a folder.

## Record

- The unit's pull request body names every work folder it made outside its checkout, by absolute path («Pull Request Body» in [issues-and-prs.md](issues-and-prs.md)). A folder made after the pull request opened is added to the body.
- With `hosting.platform = "none"` the unit has no pull request («Scaling The Order» in [request-lifecycle.md](../operating-model/request-lifecycle.md)), so the body of its merge commit, the unit's record there, names them instead, one line `Work-Folder: <absolute path>` per folder; a later merge of the same task branch repeats every line.
- Cleanup deletes only the folders the pull request body or that merge commit body names. That way it finds them even when `policy.work_root` was empty or has changed since, and never deletes a folder at the same path that another unit made.

## Deletion

Delete a work folder by its exact path, never `<work_root>` or `<work_root>/<project.name>`, after making sure nothing is using it, including programs opened on it such as an engine editor.

1. In the check and the delete below, write `<folder>` so that it ends with the folder's own name, with nothing after it: no trailing `/` or `\`, and no trailing `.` segment. With anything after the name, `test -L` reads the folder a link points to and reports no link; with a trailing `/` or `\`, `rm -rf` then deletes the contents of that folder.
2. When the path holds `$`, a backtick, or a quote, stop and ask the user: the shell can read it as another folder.
3. When the folder itself is a link or junction (`test -L "<folder>"` succeeds; on Windows, in PowerShell, `(Get-Item -LiteralPath "<folder>" -Force).Attributes` includes `ReparsePoint`), stop and ask the user.
4. On Windows, clear the links in it per «Links On Windows».
5. Delete it: `rm -rf -- "<folder>"` in a POSIX shell, `Remove-Item -LiteralPath "<folder>" -Recurse -Force` in PowerShell.

## Links On Windows

On Windows, clear the links and junctions in a folder before anything deletes it, always in PowerShell; from another shell, run each command as `powershell.exe -NoProfile -Command '<command>'` and write the folder as `C:/…`.

1. When the path holds `$`, a backtick, or a quote, stop and ask the user, as in «Deletion».
2. When a command below cannot find part of a path, or lists a line with nothing before its first colon, as with a path of about 260 characters or more while long paths are off in Windows, run it again with the folder written as `\\?\C:\…`, backslashes only.
3. List the links: `Get-ChildItem -LiteralPath "<folder>" -Recurse -Force -Attributes ReparsePoint | ForEach-Object { "$($_.LinkType): $($_.FullName)" }`.
4. Delete the links, never what they point to: `(Get-ChildItem -LiteralPath "<folder>" -Recurse -Force -Attributes ReparsePoint) | Where-Object LinkType | ForEach-Object { $_.Delete() }`.
5. List again; when that prints anything, an error included, stop and ask the user.

Why PowerShell: Git Bash takes a junction whose target is a volume path (`\\?\Volume{…}\…`) for an ordinary folder, so `test -L` and `find -type l` miss it, and `rm -rf` deletes the files it points to (as of 2026-12, tested with Git for Windows 2.41.0).
