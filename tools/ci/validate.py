"""Repository-only checks; never implies that Unity tests ran."""
import csv
import json
import re
import subprocess
import sys
from pathlib import Path

PIN = "6000.7.0f1"
REVISION = "ea2b73bb28cf"
GUID = re.compile(r"^guid: ([0-9a-f]{32})$", re.M)
PACKAGE_ID = re.compile(r"^P\d{2}-\d{2}$")
STATUSES = {"TODO", "IN_PROGRESS", "VERIFY", "DONE", "BLOCKED"}
SECRET_PATH = re.compile(r"(?:^|/)(?:\.env(?:\..*)?|secrets?|\.secrets)(?:/|$)|\.(?:ulf|alf|lic|p12|pfx|key)$|UnityEntitlementLicense\.xml$", re.I)
SECRET_TEXT = re.compile(rb"-----BEGIN (?:[A-Z ]+ )?PRIVATE KEY-----|gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{40,}|AKIA[A-Z0-9]{16}")
GENERATED = {"library", "temp", "logs", "usersettings", "testresults", "build", "builds", "obj"}


def check(root, tracked):
    errors = []
    def require(condition, message):
        if not condition:
            errors.append(message)

    paths = set(tracked)
    meta = {}
    for path in sorted(paths):
        file = root / path
        require(file.is_file() and not file.is_symlink(), f"Not a regular tracked file: {path}")
        require(path.split("/")[0].lower() not in GENERATED, f"Generated path: {path}")
        require(not SECRET_PATH.search(path) or path.endswith("/.env.example") or path == ".env.example",
                f"Forbidden credential path: {path}")
        if file.is_file() and not file.is_symlink():
            require(not SECRET_TEXT.search(file.read_bytes()), f"Possible credential in {path}")
        if path.startswith("Assets/"):
            if path.endswith(".meta"):
                if not file.is_file():
                    continue
                match = GUID.search(file.read_text(encoding="utf-8-sig"))
                require(bool(match), f"Invalid metadata GUID: {path}")
                if match:
                    guid = match.group(1)
                    require(guid not in meta, f"Duplicate GUID: {path} and {meta.get(guid)}")
                    meta[guid] = path
                target = path[:-5]
                require(target in paths or any(v.startswith(target + "/") for v in paths),
                        f"Orphan metadata: {path}")
            else:
                require(path + ".meta" in paths, f"Missing metadata: {path}")
            for parent in Path(path).parents:
                name = parent.as_posix()
                if name.startswith("Assets/"):
                    require(name + ".meta" in paths, f"Missing folder metadata: {name}")

    version = (root / "ProjectSettings/ProjectVersion.txt").read_text()
    require(f"m_EditorVersion: {PIN}\n" in version, "Incorrect Editor pin")
    require(f"m_EditorVersionWithRevision: {PIN} ({REVISION})" in version, "Incorrect Editor revision")
    manifest = json.loads((root / "Packages/manifest.json").read_text())
    lock = json.loads((root / "Packages/packages-lock.json").read_text())
    for name, value in manifest["dependencies"].items():
        entry = lock["dependencies"].get(name, {})
        require(entry.get("version") == value and entry.get("depth") == 0,
                f"Direct dependency mismatch: {name}")
    rows = json.loads((root / "docs/BACKLOG.json").read_text())
    with (root / "docs/BACKLOG.csv").open(encoding="utf-8-sig", newline="") as stream:
        csv_rows = list(csv.DictReader(stream, delimiter=";"))
    md = re.findall(r"^### (P\d{2}-\d{2})[^\n]*\n\*\*Status:\*\* (\w+)",
                    (root / "docs/BACKLOG.md").read_text(), re.M)
    pairs = [(r["id"], r["status"]) for r in rows]
    require(len(pairs) == 84 and len(set(k for k, _ in pairs)) == 84, "Backlog ID count")
    require(all(PACKAGE_ID.fullmatch(k) and v in STATUSES for k, v in pairs), "Invalid backlog row")
    require(pairs == md == [(r["ID"], r["Status"]) for r in csv_rows], "Backlog formats disagree")
    return sorted(set(errors))


def main():
    root = Path(__file__).resolve().parents[2]
    tracked = subprocess.check_output(["git", "ls-files", "-z"], cwd=root).decode().split("\0")
    errors = check(root, [p for p in tracked if p])
    for error in errors:
        print(error, file=sys.stderr)
    print(f"Repository validation: {len(errors)} error(s)")
    return bool(errors)


if __name__ == "__main__":
    sys.exit(main())
