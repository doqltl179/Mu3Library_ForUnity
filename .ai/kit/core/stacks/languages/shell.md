---
id: shell
title: Shell (Bash, sh, PowerShell)
kind: language
applies_to: ["**/*.sh", "**/*.bash", "**/*.ps1", "**/*.psm1"]
related: [docker, github-actions]
volatility: volatile
reviewed: 2026-12-23
sources: ["https://www.gnu.org/software/bash/manual/", "https://tiswww.case.edu/php/chet/bash/NEWS", "https://github.com/apple-oss-distributions/bash", "https://pubs.opengroup.org/onlinepubs/9799919799/", "https://git.kernel.org/pub/scm/utils/dash/dash.git", "https://github.com/koalaman/shellcheck/wiki", "https://www.gnu.org/software/grep/manual/", "https://git-scm.com/docs/git-ls-files", "https://learn.microsoft.com/en-us/powershell/scripting/overview", "https://learn.microsoft.com/en-us/previous-versions/powershell/scripting/whats-new/what-s-new-in-powershell-70", "https://learn.microsoft.com/en-us/powershell/scripting/install/powershell-support-lifecycle", "https://devblogs.microsoft.com/powershell/announcing-powershell-7-7/", "https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.core/about/about_character_encoding", "https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.core/about/about_preference_variables", "https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.core/about/about_automatic_variables", "https://learn.microsoft.com/en-us/powershell/scripting/developer/cmdlet/approved-verbs-for-windows-powershell-commands"]
---

# Shell (Bash, sh, PowerShell)

## Detect
- Interpreter from the shebang (`#!/usr/bin/env bash`, `#!/bin/sh`) or extension. A `sh` script must stay POSIX: no arrays, `[[ ]]`, `<<<`, or `function` keyword.
- Target OS and runner: CI image, container base image (`/bin/sh` is often dash or BusyBox, not bash), macOS (BSD tools, bash 3.2), Windows.
- PowerShell edition: `#Requires -Version`/`-PSEdition`, and whether callers run `pwsh` (PowerShell 7) or `powershell` (Windows PowerShell 5.1).
- Lint and format config: `.shellcheckrc`, shfmt settings in `.editorconfig`, `PSScriptAnalyzerSettings.psd1`; Pester tests (`*.Tests.ps1`).

## Conventions
- Bash: start with `set -euo pipefail`. POSIX `sh`: `set -eu`, and add `pipefail` only when every target shell supports it (see «Version Notes»).
- Quote every expansion: `"$var"`, `"$@"`, `"$(cmd)"`. Build argument lists as bash arrays, not strings.
- Use `$(...)` not backticks; `[[ ]]` in bash and `[ ]` in `sh`; `printf` instead of `echo` for arbitrary data; `read -r`; `command -v` instead of `which`.
- Declare function variables `local` in bash; handle `cd` failure (`cd "$dir" || exit 1`).
- Create temp files with `mktemp` and remove them in `trap '...' EXIT`.
- Validate paths before deleting: `rm -rf -- "${target:?}"` aborts when the variable is unset or empty. Never `rm -rf` a variable or glob that was not validated.
- PowerShell: start scripts with `Set-StrictMode -Version Latest` and `$ErrorActionPreference = 'Stop'`; check `$LASTEXITCODE` after native commands.
- PowerShell: name functions `Verb-Noun` with approved verbs (`Get-Verb`); use `[CmdletBinding()]` and typed `param()` with validation attributes; support `-WhatIf` via `SupportsShouldProcess` in destructive functions; write full cmdlet and parameter names, not aliases.

## Verify
- `commands.lint`, or `shellcheck <file>` (add `-s sh` or `-s bash` when there is no shebang); `bash -n <file>` for syntax; `shfmt -d <file>` when the project uses shfmt.
- PowerShell: `Invoke-ScriptAnalyzer -Path <file>`; `Invoke-Pester` when tests exist.
- Run portable scripts on every target OS and shell, for example through the CI matrix.

## Pitfalls
- Unquoted expansions word-split and glob; `for f in $(ls)` breaks on spaces. Iterate globs directly, or use `find ... -print0` with `while IFS= read -r -d ''`.
- `set -e` does not fire inside `if`/`while` conditions, `&&`/`||` lists, or functions called from them; check critical commands explicitly.
- GNU-only forms fail on BSD/macOS: `sed -i` without a suffix argument, `date -d`, `stat -c`. Use portable alternatives or branch on `uname`.
- CRLF line endings break bash scripts (`$'\r': command not found`); keep LF. Read a file's line endings with `git ls-files --eol <path>` or `file <path>`, not by counting `\r` with `grep`: on Windows, GNU grep may read each CR-LF pair as a plain newline unless `-U` is given.
- PowerShell functions return every uncaptured value; assign unwanted results to `$null` or cast to `[void]`.
- PowerShell: put `$null` on the left (`$null -eq $x`); with a collection on the left, the comparison filters elements instead.
- PowerShell: `$LASTEXITCODE` changes only when a native program exits or a script calls `exit`, and always in the global scope: assigning `$LASTEXITCODE` in any other scope, such as a function, a script block, or a script run with `&`, makes a local copy that native programs do not update. A command that cannot start, such as a POSIX-only `VAR=value cmd`, and a cmdlet leave the previous value, so a failure can read as `0` and a success as an earlier non-zero code.
- PowerShell: to check a command that may not start or may be a cmdlet, such as a command string from configuration, set `$global:LASTEXITCODE = 0` before it, read `$?` in the very next statement, with the command not wrapped in `(...)`, `$(...)`, or `@(...)` (see «Version Notes»), and treat it as failed when `$?` is `$false` or `$global:LASTEXITCODE` is not `0`. `$?` covers only that command as a whole, so a native program that fails inside a function or a script ending without `exit` reads as success; the exit code catches it. Neither catches a non-terminating failure inside a function or a script, such as a failed cmdlet, nor a failed native program followed by one that succeeds. A script whose last native program exits non-zero on purpose reads as failed unless it ends with `exit 0`.

## Version Notes
- macOS `/bin/bash` is bash 3.2: associative arrays, `mapfile`/`readarray`, and `${var,,}` need bash 4.0+ (as of 2026-12, per Apple's open-source bash distribution and the bash NEWS file).
- POSIX.1-2024 standardizes `set -o pipefail`, but older `/bin/sh` implementations reject it, for example dash before 0.5.13; confirm the target image's `sh` before using it in `sh` scripts (as of 2026-12, per pubs.opengroup.org and the dash repository).
- Pipeline chains (`&&`, `||`), the ternary `? :`, and `??` require PowerShell 7.0+; Windows PowerShell 5.1 rejects them (as of 2026-12, per learn.microsoft.com What's New in PowerShell 7.0).
- Windows PowerShell 5.1 resets `$?` to `$true` after a statement wrapped in `(...)`, `$(...)`, or `@(...)`, so a failure inside reads as success; PowerShell 7 keeps the status of the last command inside (as of 2026-12, per learn.microsoft.com about_Automatic_Variables).
- PowerShell 7 writes `utf8NoBOM` by default. Windows PowerShell 5.1 writes UTF-16LE from `Out-File` and `>`, the ANSI code page from `Set-Content`, and always adds a BOM with `-Encoding UTF8`; pass `-Encoding` explicitly whenever 5.1 writes files (as of 2026-12, per learn.microsoft.com about_Character_Encoding).
- Windows PowerShell 5.1 reads BOM-less script files as ANSI; save a `.ps1` that contains non-ASCII characters as UTF-8 with BOM when 5.1 must run it (as of 2026-12, per learn.microsoft.com about_Character_Encoding).
- PowerShell 7.4+ supports `$PSNativeCommandUseErrorActionPreference = $true` (default `$false`), which turns non-zero native exit codes into errors handled by `$ErrorActionPreference`; elsewhere check `$LASTEXITCODE` (as of 2026-12, per learn.microsoft.com about_Preference_Variables).
- PowerShell 7.6 is the current LTS (supported until 2028-11-14); 7.4 and 7.5 have been out of support since 2026-11-10. 7.7 (2026-11-10) is a short-term release, and its MSIX package cannot install for all users or service accounts yet, so target 7.6 in new CI images and installers (as of 2026-12, per learn.microsoft.com PowerShell Support Lifecycle and the 7.7 announcement).
