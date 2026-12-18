import os
import unittest
from pathlib import Path
from unittest.mock import patch
from local_unity import (
    CONTEXT, ORIGIN, EDITOR_WHITESPACE_FILES, check_checkout,
    editor_environment, publish, remote_sha, require_clean, PLAY_CONTEXT, test_command,
    PreflightError, preflight_error_message,
)

ROOT = Path(".")
SHA = "a" * 40


class LocalUnityTests(unittest.TestCase):
    def test_preflight_mismatch_explains_explicit_ref(self):
        message = preflight_error_message(PreflightError("mismatch"))
        self.assertIn("--ref refs/heads/<branch>", message)

    def test_preflight_known_reasons_are_actionable(self):
        for reason in ("dirty", "ref", "origin", "remote", "head"):
            with self.subTest(reason=reason):
                self.assertNotEqual(preflight_error_message(PreflightError(reason)),
                                    "Unknown preflight check.")

    def test_preflight_unknown_errors_do_not_expose_details(self):
        self.assertEqual(preflight_error_message(ValueError("secret fixture")), "ValueError")
        self.assertEqual(preflight_error_message(PreflightError("secret fixture")),
                         "Unknown preflight check.")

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

    def test_both_modes_request_a_cli_report_even_on_silent_success(self):
        for mode in ("EditMode", "PlayMode"):
            with self.subTest(mode=mode):
                cmd = test_command(mode, Path("results.xml"), Path("editor.log"))
                self.assertEqual(cmd[:4], ["unity", "--format", "json", "test"])
                self.assertIn("--output", cmd[:cmd.index("--")])
                self.assertIn("-logFile", cmd[cmd.index("--") + 1:])

    def test_editmode_is_headless(self):
        cmd = test_command("EditMode", Path("results.xml"), Path("editor.log"))
        self.assertIn("-nographics", cmd)
        self.assertIn("EditMode", cmd)

    def test_playmode_preserves_graphics(self):
        cmd = test_command("PlayMode", Path("results.xml"), Path("editor.log"))
        self.assertNotIn("-nographics", cmd)
        self.assertIn("PlayMode", cmd)

    def test_unknown_test_mode_rejected(self):
        with self.assertRaises(ValueError):
            test_command("Unknown", Path("results.xml"), Path("editor.log"))

    @patch("local_unity.run")
    def test_playmode_status_separate(self, run):
        run.return_value = '{"id":42,"state":"success","context":"' + PLAY_CONTEXT + '"}'
        self.assertEqual(publish(ROOT, SHA, "success", "1 passed", PLAY_CONTEXT), 42)
        self.assertIn("context=" + PLAY_CONTEXT, run.call_args.args[0])

    @patch("local_unity.run")
    def test_unknown_context_rejected(self, run):
        with self.assertRaises(ValueError):
            publish(ROOT, SHA, "success", "1 passed", "arbitrary")
        run.assert_not_called()

    @patch.dict(os.environ, {"HOME": "/home/test", "GH_TOKEN": "fixture",
                             "GITHUB_TOKEN": "fixture", "UNITY_LICENSE_SERIAL": "fixture"}, clear=True)
    def test_editor_environment_drops_credentials(self):
        self.assertEqual(editor_environment(), {"HOME": "/home/test"})


if __name__ == "__main__":
    unittest.main()
