import json
from pathlib import Path
import struct
import tempfile
import unittest

from evidence import check_private_log, verify_build
from validate import PIN, REVISION


class EvidenceTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.provenance = self.root / "provenance.json"
        self.executable = self.root / "player"
        self.log = self.root / "build.log"
        self.sha = "a" * 40
        self.target = "StandaloneLinux64"
        self.data = {
            "schemaVersion": 1, "outcome": "success", "exitCode": 0,
            "source": {"vcs": "git", "revision": self.sha, "dirty": False},
            "editor": {"version": PIN, "changeset": REVISION, "architecture": "x86_64"},
            "build": {"target": self.target, "executeMethod": "CampingEmpire.Editor.DevelopmentBuildRunner.Build"},
        }
        header = bytearray(64)
        header[:6] = b"\x7fELF\x02\x01"
        struct.pack_into("<HH", header, 16, 3, 62)
        self.executable.write_bytes(header)
        self.log.write_text("CE_DEVELOPMENT_BUILD_SUCCESS StandaloneLinux64 100\n")

    def verify(self):
        self.provenance.write_text(json.dumps(self.data))
        return verify_build(self.provenance, self.executable, self.log, self.sha, self.target)

    def test_linux_build(self):
        self.assertEqual(self.verify()["commit"], self.sha)

    def test_windows_build(self):
        self.target = "StandaloneWindows64"
        self.data["build"]["target"] = self.target
        header = bytearray(64)
        header[:2] = b"MZ"
        struct.pack_into("<I", header, 60, 64)
        pe = bytearray(26)
        pe[:4] = b"PE\0\0"
        struct.pack_into("<H", pe, 4, 0x8664)
        struct.pack_into("<H", pe, 24, 0x20B)
        self.executable.write_bytes(header + pe)
        self.log.write_text("CE_DEVELOPMENT_BUILD_SUCCESS StandaloneWindows64 100\n")
        self.assertEqual(self.verify()["target"], self.target)

    def test_dirty_source(self):
        self.data["source"]["dirty"] = True
        with self.assertRaises(ValueError):
            self.verify()

    def test_wrong_sha(self):
        self.data["source"]["revision"] = "b" * 40
        with self.assertRaises(ValueError):
            self.verify()

    def test_wrong_revision(self):
        self.data["editor"]["changeset"] = "unknown"
        with self.assertRaises(ValueError):
            self.verify()

    def test_failed_build(self):
        self.data["exitCode"] = 1
        with self.assertRaises(ValueError):
            self.verify()

    def test_missing_marker(self):
        self.log.write_text("Editor terminated without result")
        with self.assertRaises(ValueError):
            self.verify()

    def test_fatal_after_marker(self):
        with self.log.open("a") as stream:
            stream.write("Caught fatal signal\n")
        with self.assertRaises(ValueError):
            self.verify()

    def test_wrong_binary(self):
        self.executable.write_bytes(b"not an executable")
        with self.assertRaises(ValueError):
            self.verify()

    def test_token_signature(self):
        self.log.write_bytes(b"gh" + b"p_" + b"x" * 40)
        with self.assertRaisesRegex(ValueError, "^Credential-like signature in private log$"):
            check_private_log(self.log)

    def test_authorization_header(self):
        self.log.write_bytes(b"Authorization: Bearer " + b"fixture" * 8)
        with self.assertRaises(ValueError):
            check_private_log(self.log)

    def test_empty_log(self):
        self.log.write_bytes(b"")
        with self.assertRaises(ValueError):
            check_private_log(self.log)


if __name__ == "__main__":
    unittest.main()
