import os
import unittest
from pathlib import Path
from unittest.mock import patch
from local_unity import (
    CONTEXT, ORIGIN, EDITOR_WHITESPACE_FILES, check_checkout,
    editor_environment, publish, remote_sha, require_clean,
)

ROOT = Path(".")
SHA = "a" * 40


class LocalUnityTests(unittest.TestCase):
    @patch("local_unity.git")
    def test_remote_revision_exact(self, git):
        git.side_effect = [ORIGIN, SHA + "\trefs/heads/main"]
        self.assertEqual(remote_sha(ROOT, "refs/heads/main"), SHA)

    @patch("local_unity.git")
    def test_remote_wrong_ref(self, git):
        git.side_effect = [ORIGIN, SHA + "\trefs/heads/other"]
        with self.assertRaises(ValueError):
            remote_sha(ROOT, "refs/heads/main")

    @patch("local_unity.git")
    def test_wrong_origin(self, git):
        git.return_value = "https://example.invalid/repo"
        with self.assertRaises(ValueError):
            remote_sha(ROOT, "refs/heads/main")

    @patch("local_unity.git")
    def test_pr_ref_rejected(self, git):
        with self.assertRaises(ValueError):
            remote_sha(ROOT, "refs/pull/42/head")
        git.assert_not_called()

    @patch("local_unity.git")
    def test_dirty_rejected(self, git):
        git.return_value = "?? Assets/Injected.cs"
        with self.assertRaises(ValueError):
            require_clean(ROOT)

    @patch("local_unity.git")
    def test_checkout_change_rejected(self, git):
        git.side_effect = [SHA, "", "", "Packages/packages-lock.json\0"]
        with self.assertRaises(ValueError):
            check_checkout(ROOT, SHA)

    @patch("local_unity.git")
    def test_checkout_revision_rejected(self, git):
        git.return_value = "b" * 40
        with self.assertRaises(ValueError):
            check_checkout(ROOT, SHA)

    @patch("local_unity.git")
    def test_only_generated_whitespace_checked(self, git):
        files = sorted(EDITOR_WHITESPACE_FILES)
        git.side_effect = [SHA, "", "", "\0".join(files) + "\0", ""]
        check_checkout(ROOT, SHA)
        git.assert_called_with(ROOT, "diff", "--exit-code", "--ignore-space-at-eol",
                               "HEAD", "--", *files)

    @patch("local_unity.git")
    def test_staged_changes_rejected(self, git):
        git.side_effect = [SHA, "ProjectSettings/ShaderGraphSettings.asset\0"]
        with self.assertRaises(ValueError):
            check_checkout(ROOT, SHA)

    @patch("local_unity.git")
    def test_untracked_changes_rejected(self, git):
        git.side_effect = [SHA, "", "Assets/Unexpected.cs\0"]
        with self.assertRaises(ValueError):
            check_checkout(ROOT, SHA)

    @patch("local_unity.run")
    def test_status_acknowledged(self, run):
        run.return_value = '{"id":42,"state":"success","context":"' + CONTEXT + '"}'
        self.assertEqual(publish(ROOT, SHA, "success", "5 passed"), 42)
        self.assertIn("repos/rygos/camping_empire/statuses/" + SHA, run.call_args.args[0])

    @patch("local_unity.run")
    def test_wrong_acknowledgement_rejected(self, run):
        run.return_value = '{"id":42,"state":"pending","context":"' + CONTEXT + '"}'
        with self.assertRaises(ValueError):
            publish(ROOT, SHA, "success", "5 passed")

    @patch.dict(os.environ, {"HOME": "/home/test", "GH_TOKEN": "fixture",
                             "GITHUB_TOKEN": "fixture", "UNITY_LICENSE_SERIAL": "fixture"}, clear=True)
    def test_editor_environment_drops_credentials(self):
        self.assertEqual(editor_environment(), {"HOME": "/home/test"})


if __name__ == "__main__":
    unittest.main()
