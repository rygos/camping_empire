import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch
from check_results import validate_report
from validate import check, SECRET_PATH, SECRET_TEXT


class ReportTests(unittest.TestCase):
    def report(self, xml):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "result.xml"
            path.write_text(xml)
            return validate_report(path)

    def test_pass(self):
        self.assertEqual(self.report('<test-run result="Passed" total="1" passed="1" failed="0" skipped="0" inconclusive="0"><test-case result="Passed"/></test-run>'), 1)

    def test_failed(self):
        with self.assertRaises(ValueError):
            self.report('<test-run result="Failed" total="1" passed="0" failed="1" skipped="0" inconclusive="0"><test-case result="Failed"/></test-run>')

    def test_empty(self):
        with self.assertRaises(ValueError):
            self.report('<test-run result="Passed" total="0" passed="0" failed="0" skipped="0" inconclusive="0"/>')

    def test_skipped(self):
        with self.assertRaises(ValueError):
            self.report('<test-run result="Passed" total="1" passed="0" failed="0" skipped="1" inconclusive="0"><test-case result="Skipped"/></test-run>')

    def test_inconsistent(self):
        with self.assertRaises(ValueError):
            self.report('<test-run result="Passed" total="1" passed="1" failed="0" skipped="0" inconclusive="0"/>')

    def test_missing(self):
        with tempfile.TemporaryDirectory() as folder:
            with self.assertRaises(FileNotFoundError):
                validate_report(Path(folder) / "missing.xml")

    def test_license_paths(self):
        for path in ("UnityEntitlementLicense.xml", "Secrets/account.json", "Assets/test.ulf", ".env"):
            self.assertIsNotNone(SECRET_PATH.search(path))

    def test_private_key_pattern(self):
        self.assertIsNotNone(SECRET_TEXT.search(b"-----BEGIN " + b"PRIVATE KEY-----"))

    def test_missing_meta(self):
        root = Path(__file__).resolve().parents[2]
        with patch("validate.SECRET_TEXT") as secret:
            secret.search.return_value = None
            errors = check(root, ["Assets/CampingEmpire/Tests/EditMode/BootstrapSmokeTests.cs"])
        self.assertTrue(any("Missing metadata:" in error for error in errors))


if __name__ == "__main__":
    unittest.main()
