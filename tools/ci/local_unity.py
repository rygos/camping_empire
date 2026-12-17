"""Run a trusted revision in a fresh checkout and optionally publish its status.

No unattended PR execution. Run only after reviewing the selected commit.
The status is an authenticated operator assertion, not a hardware attestation.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET
from datetime import datetime, timezone

from check_results import validate_report
from evidence import check_private_log
from validate import PIN, REVISION

REPOSITORY = "rygos/camping_empire"
ORIGIN = "https://github.com/" + REPOSITORY + ".git"
CONTEXT = "camping-empire/local-unity-editmode"
PLAY_CONTEXT = "camping-empire/local-unity-playmode"
MODES = {"EditMode": (CONTEXT, 5), "PlayMode": (PLAY_CONTEXT, 1)}
REF = re.compile(r"refs/heads/[A-Za-z0-9][A-Za-z0-9._/-]*")
SHA = re.compile(r"[0-9a-f]{40}")
# Unity rewrites empty YAML scalar whitespace in these generated settings.
EDITOR_WHITESPACE_FILES = frozenset({
    "ProjectSettings/ProjectAuditorSettings.asset",
    "ProjectSettings/ShaderGraphSettings.asset",
    "ProjectSettings/ProjectSettings.asset",
    "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset",
})


PREFLIGHT_REASONS = {
    "dirty": "Commit or remove tracked/untracked changes first.",
    "ref": "Use a reviewed refs/heads/... branch, not a PR ref.",
    "origin": "Origin does not match the canonical repository.",
    "remote": "Cannot establish exact remote revision.",
    "head": "Invalid HEAD.",
    "mismatch": "HEAD differs from the remote branch tip. Review the commit and specify --ref refs/heads/<branch>.",
}


class PreflightError(ValueError):
    def __init__(self, reason):
        super().__init__(reason)
        self.reason = reason


def preflight_error_message(exc):
    # Only emit fixed messages. Subprocess errors and arbitrary exception
    # strings can contain credentials, paths or sensitive remote output.
    if isinstance(exc, PreflightError):
        return PREFLIGHT_REASONS.get(exc.reason, "Unknown preflight check.")
    return type(exc).__name__


def run(args, cwd, **kwargs):
    output = subprocess.run(args, cwd=cwd, check=True, text=True,
                            stdout=subprocess.PIPE, stderr=subprocess.PIPE, **kwargs).stdout
    return output if "-z" in args else output.strip()


def git(root, *args):
    return run(["git", *args], root)


def require_clean(root):
    if git(root, "status", "--porcelain", "--untracked-files=all"):
        raise PreflightError("dirty")


def remote_sha(root, ref):
    if not REF.fullmatch(ref):
        raise PreflightError("ref")
    if git(root, "remote", "get-url", "origin") != ORIGIN:
        raise PreflightError("origin")
    line = git(root, "ls-remote", "--exit-code", "origin", ref).split()
    if len(line) != 2 or line[1] != ref or not SHA.fullmatch(line[0]):
        raise PreflightError("remote")
    return line[0]


def publish(root, sha, state, description, context=CONTEXT):
    if (not SHA.fullmatch(sha) or state not in {"pending", "success", "failure", "error"}
            or context not in {CONTEXT, PLAY_CONTEXT}):
        raise ValueError("Invalid status")
    result = run(["gh", "api", "--method", "POST",
                  f"repos/{REPOSITORY}/statuses/{sha}",
                  "-f", f"state={state}", "-f", f"context={context}",
                  "-f", f"description={description}", "--jq",
                  "{id, state, context}"], root)
    status = json.loads(result)
    if status["state"] != state or status["context"] != context or not status["id"]:
        raise ValueError("GitHub did not acknowledge the requested status")
    return status["id"]


def check_checkout(root, sha):
    if git(root, "rev-parse", "HEAD") != sha:
        raise ValueError("Checkout revision changed")
    if git(root, "diff", "--cached", "--name-only", "-z"):
        raise ValueError("Staged changes in verification checkout")
    if git(root, "ls-files", "--others", "--exclude-standard", "-z"):
        raise ValueError("Untracked changes in verification checkout")
    changed = set(filter(None, git(root, "diff", "--name-only", "-z", "HEAD").split("\0")))
    if not changed <= EDITOR_WHITESPACE_FILES:
        raise ValueError("Unity changed tracked project inputs")
    if changed:
        git(root, "diff", "--exit-code", "--ignore-space-at-eol", "HEAD", "--", *sorted(changed))


def editor_environment():
    # Keep only application/session variables needed by the licensed local
    # editor. No GitHub token or CI signing credentials passed to Unity.
    allowed = {"PATH", "HOME", "USER", "LOGNAME", "LANG", "LC_ALL",
               "DISPLAY", "WAYLAND_DISPLAY", "XAUTHORITY", "DBUS_SESSION_BUS_ADDRESS",
               "XDG_RUNTIME_DIR", "XDG_CONFIG_HOME", "XDG_CACHE_HOME", "XDG_DATA_HOME",
               "TMPDIR"}
    return {key: value for key, value in os.environ.items() if key in allowed}


def test_command(mode, report, log):
    if mode not in MODES:
        raise ValueError("Unsupported test mode")
    flags = ["-nographics"] if mode == "EditMode" else []
    # Human output can be empty on success. Keep a CLI report alongside the editor log and NUnit XML.
    return ["unity", "--format", "json", "test", ".", "--editor-version", PIN, "--mode", mode,
            "--output", str(report), "--timeout", "1200", "--", *flags,
            "-logFile", str(log)]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--publish", action="store_true", help="Publish status for reviewed origin branch")
    parser.add_argument("--ref", default="refs/heads/main")
    parser.add_argument("--mode", choices=tuple(MODES), default="EditMode")
    args = parser.parse_args()
    context, minimum = MODES[args.mode]
    root = Path(__file__).resolve().parents[2]
    require_clean(root)
    sha = git(root, "rev-parse", "HEAD")
    if not SHA.fullmatch(sha):
        raise PreflightError("head")
    if args.publish and remote_sha(root, args.ref) != sha:
        raise PreflightError("mismatch")
    stamp = datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%S%fZ")
    evidence = root / "TestResults" / "local-ci" / sha / stamp
    evidence.mkdir(parents=True, exist_ok=False)
    report = evidence / "results.xml"
    log = evidence / "editor.log"
    summary = {"commit": sha, "context": context, "mode": args.mode, "editor": PIN,
               "revision": REVISION, "started_utc": stamp, "result": "error",
               "published": False}
    pending = False
    try:
        if args.publish:
            summary["pending_status_id"] = publish(root, sha, "pending", f"Local Unity {PIN} {args.mode} running", context)
            pending = True
        temp_root = root / "Temp"
        temp_root.mkdir(exist_ok=True)
        with tempfile.TemporaryDirectory(prefix="local-ci-", dir=temp_root) as folder:
            checkout = Path(folder) / "project"
            git(root, "clone", "--no-local", "--no-hardlinks", "--no-checkout", str(root), str(checkout))
            git(checkout, "checkout", "--detach", sha)
            require_clean(checkout)
            version = (checkout / "ProjectSettings/ProjectVersion.txt").read_text()
            if f"{PIN} ({REVISION})" not in version:
                raise ValueError("Unexpected project editor revision")
            summary["manifest_sha256"] = hashlib.sha256((checkout / "Packages/manifest.json").read_bytes()).hexdigest()
            summary["lock_sha256"] = hashlib.sha256((checkout / "Packages/packages-lock.json").read_bytes()).hexdigest()
            command = test_command(args.mode, report, log)
            summary["command"] = command
            with (evidence / "cli.log").open("w") as stream:
                proc = subprocess.run(command, cwd=checkout, env=editor_environment(),
                                      stdout=stream, stderr=subprocess.STDOUT, timeout=1260)
            summary["exit_code"] = proc.returncode
            if proc.returncode:
                raise ValueError("Unity process failed")
            count = validate_report(report)
            if count < minimum:
                raise ValueError("Fewer than the required minimum tests")
            if not log.is_file():
                raise ValueError("Missing Unity editor log")
            log_hash = check_private_log(log)
            check_private_log(evidence / "cli.log")
            log_text = log.read_text(errors="replace")
            if f"Unity Editor version:    {PIN} ({REVISION})" not in log_text:
                raise ValueError("Actual editor revision not confirmed")
            if re.search(r"error CS\d+|Caught fatal signal", log_text):
                raise ValueError("Compiler error or fatal editor signal")
            if "Test run completed. Exiting with code 0" not in log_text:
                raise ValueError("Missing successful Unity test completion")
            check_checkout(checkout, sha)
            summary.update(passed=count, xml_sha256=hashlib.sha256(report.read_bytes()).hexdigest(),
                           log_sha256=log_hash)
        if args.publish:
            require_clean(root)
            if git(root, "rev-parse", "HEAD") != sha or remote_sha(root, args.ref) != sha:
                raise ValueError("Reviewed revision changed during test")
            description = f"Local Unity {PIN} {args.mode}: {count}/{count} passed XML {summary['xml_sha256'][:16]}"
            summary["status_id"] = publish(root, sha, "success", description, context)
            summary["published"] = True
        summary["result"] = "passed"
        print(f"Local Unity {sha}: {count}/{count} passed")
    except (OSError, ValueError, KeyError, ET.ParseError, subprocess.SubprocessError) as exc:
        summary["error_type"] = type(exc).__name__
        summary["result"] = "failed"
        if pending:
            try:
                summary["status_id"] = publish(root, sha, "failure", "Local Unity verification failed; see private evidence", context)
                summary["published"] = True
            except (OSError, ValueError, KeyError, subprocess.SubprocessError):
                summary["status_publication_failed"] = True
        print(f"Local Unity verification failed: {type(exc).__name__}", file=sys.stderr)
    finally:
        summary["finished_utc"] = datetime.now(timezone.utc).isoformat()
        (evidence / "summary.json").write_text(json.dumps(summary, indent=2) + "\n")
        print(f"Private evidence: {evidence}")
    return 0 if summary["result"] == "passed" else 1


if __name__ == "__main__":
    try:
        sys.exit(main())
    except (OSError, ValueError, subprocess.SubprocessError) as exc:
        print(f"Preflight failed: {preflight_error_message(exc)}", file=sys.stderr)
        sys.exit(1)
