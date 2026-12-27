"""Runs the tool tests in several processes at once: python tools/cli/tests/run_parallel.py

Most tests run compile-unity.sh or test-unity.sh against a fake Unity and wait for the processes it
starts, so several at once finish sooner. Each process takes a few tests of one class at a time, so
that the class's fixture is built once for them. The tests marked with shell_harness.runs_alone,
which time something that a busy machine delays, run after the others, one at a time.

With tools/cli/src in PYTHONPATH, python -m unittest discover -s tools/cli/tests runs the same tests
one after another.
"""

from __future__ import annotations

import argparse
import io
import math
import os
import sys
import time
import unittest
from concurrent.futures import ProcessPoolExecutor, as_completed
from dataclasses import dataclass
from pathlib import Path
from typing import Iterator

TESTS = Path(__file__).resolve().parent
# The most tests of one class that a process takes at a time.
BATCH_SIZE = 5


@dataclass(frozen=True)
class BatchResult:
    """What one process reports of the tests it ran; output holds the failures alone."""

    ran: int
    failed: int
    skipped: int
    output: str


def flatten(suite: unittest.TestSuite) -> Iterator[unittest.TestCase]:
    for test in suite:
        if isinstance(test, unittest.TestSuite):
            yield from flatten(test)
        else:
            yield test


def stays_here(test: unittest.TestCase) -> bool:
    """Whether a test runs after the others: one marked runs_alone, or the stand-in for a module that
    does not import, which no other process could load by its name."""
    method = getattr(test, test.id().rpartition(".")[2])
    return hasattr(method, "runs_alone") or hasattr(test, "runs_alone") or type(test).__module__ == "unittest.loader"


def batches(tests: list[unittest.TestCase]) -> list[list[str]]:
    """The tests' names in batches of one class each, those of the class with the most tests first.

    The tests of a class are dealt out to its batches in turn, since long ones often stand together.
    """
    classes: dict[type, list[str]] = {}
    for test in tests:
        classes.setdefault(type(test), []).append(test.id())
    dealt: list[list[str]] = []
    for names in sorted(classes.values(), key=len, reverse=True):
        count = math.ceil(len(names) / BATCH_SIZE)
        dealt += [names[start::count] for start in range(count)]
    return dealt


def run_batch(names: list[str]) -> BatchResult:
    return run(unittest.defaultTestLoader.loadTestsFromNames(names))


def run(suite: unittest.TestSuite) -> BatchResult:
    result = unittest.TextTestRunner(stream=io.StringIO(), verbosity=0).run(suite)
    problems = [*result.errors, *result.failures]
    problems += [(test, "unexpected success\n") for test in result.unexpectedSuccesses]
    output = "".join(f"{'=' * 70}\nFAIL: {test}\n{'-' * 70}\n{details}\n" for test, details in problems)
    return BatchResult(result.testsRun, len(problems), len(result.skipped), output)


def main() -> int:
    parser = argparse.ArgumentParser(description="Run the tool tests in several processes at once.")
    parser.add_argument(
        "--jobs",
        type=int,
        default=max(1, (os.cpu_count() or 2) // 2),
        help="how many processes run tests at once (default: half the logical processors, %(default)s here)",
    )
    parser.add_argument("folder", nargs="?", type=Path, default=TESTS, help="the tests' folder (default: this file's)")
    arguments = parser.parse_args()
    if arguments.jobs < 1:
        parser.error("--jobs expects 1 or more")

    # A failure can quote a character that the console's encoding lacks.
    sys.stdout.reconfigure(errors="backslashreplace")
    # The processes started below take these over.
    sys.path[:0] = [str(TESTS.parent / "src"), str(TESTS), str(arguments.folder)]
    started = time.monotonic()
    tests = list(flatten(unittest.defaultTestLoader.discover(str(arguments.folder))))
    alone = [test for test in tests if stays_here(test)]
    together = [test for test in tests if not stays_here(test)]

    results: list[BatchResult] = []
    with ProcessPoolExecutor(arguments.jobs) as executor:
        for future in as_completed([executor.submit(run_batch, names) for names in batches(together)]):
            results.append(future.result())
            print(results[-1].output, end="", flush=True)
    results.append(run(unittest.TestSuite(alone)))
    print(results[-1].output, end="", flush=True)

    ran = sum(result.ran for result in results)
    failed = sum(result.failed for result in results)
    skipped = sum(result.skipped for result in results)
    print(f"Ran {ran} tests in {time.monotonic() - started:.0f} s with {arguments.jobs} processes: ", end="")
    print(f"{failed} failed, {skipped} skipped, {len(alone)} of them run alone")
    return 1 if failed or not tests else 0


if __name__ == "__main__":
    sys.exit(main())
