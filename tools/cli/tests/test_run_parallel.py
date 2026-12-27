from __future__ import annotations

import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

RUNNER = Path(__file__).with_name("run_parallel.py")
PASSING = """import unittest
from shell_harness import runs_alone

class Passing(unittest.TestCase):
    def test_passes(self):
        pass

    @runs_alone
    def test_passes_alone(self):
        pass

    @unittest.skip("not here")
    def test_is_skipped(self):
        pass
"""
FAILING = """import unittest

class Failing(unittest.TestCase):
    def test_fails(self):
        self.assertEqual("expected", "actual")
"""


class RunParallelTests(unittest.TestCase):
    def run_folder(self, **modules: str) -> subprocess.CompletedProcess[str]:
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        for name, text in modules.items():
            (Path(folder.name) / f"{name}.py").write_text(text, encoding="utf-8")
        return subprocess.run(
            [sys.executable, str(RUNNER), "--jobs", "2", folder.name], capture_output=True, text=True, check=False
        )

    def test_a_run_whose_tests_pass_counts_them_and_succeeds(self) -> None:
        completed = self.run_folder(test_sample_passing=PASSING)

        self.assertEqual(0, completed.returncode, completed.stdout + completed.stderr)
        self.assertRegex(completed.stdout, r"^Ran 3 tests in \d+ s with 2 processes: 0 failed, 1 skipped, 1 of them run alone$")

    def test_a_failed_test_and_a_module_that_does_not_import_fail_the_run_and_are_shown(self) -> None:
        completed = self.run_folder(
            test_sample_passing=PASSING, test_sample_failing=FAILING, test_sample_broken="import no_such_module\n"
        )

        self.assertEqual(1, completed.returncode, completed.stdout + completed.stderr)
        self.assertIn("FAIL: test_fails (test_sample_failing.Failing.test_fails)", completed.stdout)
        self.assertIn("'expected' != 'actual'", completed.stdout)
        self.assertIn("No module named 'no_such_module'", completed.stdout)
        self.assertIn("2 failed, 1 skipped", completed.stdout)
