"""Runs functions of the repository's shell entry points from the tests."""

from __future__ import annotations

import os
import subprocess
import unittest
from pathlib import Path
from typing import Mapping, Sequence, TypeVar

from common.bash import BashNotFoundError, find_bash


Test = TypeVar("Test")


def runs_alone(test: Test) -> Test:
    """Mark a test, or a class of them, that times something a busy machine delays, so that
    run_parallel.py runs it after the others, with no other test beside it."""
    test.runs_alone = True
    return test


def bash_or_skip() -> Path:
    try:
        return find_bash()
    except BashNotFoundError as error:
        raise unittest.SkipTest(str(error)) from error


def run_sourced(
    script: Path | str,
    body: str,
    environment: Mapping[str, str] | None = None,
    cwd: Path | None = None,
    arguments: Sequence[str] = (),
) -> subprocess.CompletedProcess[str]:
    """Source an entry point, which defines its functions without running it, then run body.

    Inside body the arguments are the positional parameters. script may be a spelling of the path
    for bash, such as its POSIX form on Windows, given with cwd.
    """
    return subprocess.run(
        [str(bash_or_skip()), "-c", f'source "$1"\nshift\n{body}', "harness", str(script), *arguments],
        cwd=cwd or Path(script).parent,
        env=dict(environment if environment is not None else os.environ),
        capture_output=True,
        text=True,
        encoding="utf-8",
        check=False,
    )
