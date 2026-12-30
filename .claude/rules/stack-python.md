---
paths:
  - "**/*.py"
  - "**/*.pyi"
excludeAgent: "cloud-agent"
---
<!-- agentkit:generated from .ai/kit/core/stacks/languages/python.md, .ai/project/profile.toml. Do not edit: change the source, then run `python .ai/kit/tools/agentkit.py sync`. Paths are relative to the project root. -->

# Python

## Detect
- `pylock.toml` is the standard lockfile (PEP 751); its `created-by` key names the tool that owns it.
- Python version from `requires-python`, `.python-version`, or the CI matrix. Run code in the project's virtual environment (the manager's, or `.venv/`), never the system interpreter.

## Version Notes
- Check `requires-python` before using: `X | Y` unions and `match` (3.10); `tomllib` and `except*` (3.11); `type` statements and PEP 695 generics (3.12) (as of 2026-10, per docs.python.org whatsnew).
- Python 3.14 evaluates annotations lazily (PEP 649), so unquoted forward references no longer fail at definition time there; keep quotes or `from __future__ import annotations` while older versions are supported (as of 2026-10, per docs.python.org).
- The free-threaded (no-GIL) interpreter is officially supported from 3.14 but remains a separate optional build; do not assume it (as of 2026-10, per docs.python.org).
