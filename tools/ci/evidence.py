"""Private evidence checks. Public statuses contain only fixed summaries and hashes."""
import hashlib
import json
from pathlib import Path
import re
import struct

from validate import PIN, REVISION, SECRET_TEXT

# A conservative signature scan, not a proof of absence of arbitrary secrets.
AUTH_VALUE = re.compile(rb"(?im)(?:authorization\s*[:=]\s*(?:bearer|basic)\s+|"
                        rb"(?:gh_token|github_token|unity_service_account_secret|unity_license_serial)\s*[:=]\s*)"
                        rb"['\"]?[A-Za-z0-9_./+\-=]{12,}")
SHA = re.compile(r"[0-9a-f]{40}")
TARGETS = {"StandaloneLinux64", "StandaloneWindows64"}


def digest(path):
    with Path(path).open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def check_private_log(path):
    data = Path(path).read_bytes()
    if not data:
        raise ValueError("Empty private log")
    if SECRET_TEXT.search(data) or AUTH_VALUE.search(data):
        # Never include the matching value or line in an exception or public status.
        raise ValueError("Credential-like signature in private log")
    return hashlib.sha256(data).hexdigest()


def check_executable(path, target):
    with Path(path).open("rb") as stream:
        header = stream.read(64)
        if target == "StandaloneLinux64":
            if (len(header) < 64 or header[:6] != b"\x7fELF\x02\x01"
                    or struct.unpack_from("<H", header, 18)[0] != 62
                    or struct.unpack_from("<H", header, 16)[0] not in {2, 3}):
                raise ValueError("Expected Linux x86-64 executable")
        elif target == "StandaloneWindows64":
            if len(header) < 64 or header[:2] != b"MZ":
                raise ValueError("Expected Windows executable")
            offset = struct.unpack_from("<I", header, 60)[0]
            stream.seek(offset)
            pe = stream.read(26)
            if (len(pe) != 26 or pe[:4] != b"PE\0\0"
                    or struct.unpack_from("<H", pe, 4)[0] != 0x8664
                    or struct.unpack_from("<H", pe, 24)[0] != 0x20B):
                raise ValueError("Expected Windows x86-64 PE32+")
        else:
            raise ValueError("Unsupported build target")
    return digest(path)


def verify_build(provenance, executable, log, sha, target):
    if not SHA.fullmatch(sha) or target not in TARGETS:
        raise ValueError("Invalid expected revision or target")
    data = json.loads(Path(provenance).read_text(encoding="utf-8"))
    source = data["source"]
    editor = data["editor"]
    if (data["schemaVersion"] != 1 or data["outcome"] != "success"
            or data["exitCode"] != 0 or source["vcs"] != "git"
            or source["revision"] != sha or source["dirty"] is not False
            or editor["version"] != PIN or editor["changeset"] != REVISION
            or editor["architecture"] != "x86_64" or data["build"]["target"] != target
            or data["build"].get("executeMethod") != "CampingEmpire.Editor.DevelopmentBuildRunner.Build"):
        raise ValueError("Build provenance does not match expected clean revision and target")
    log_hash = check_private_log(log)
    text = Path(log).read_text(errors="replace")
    marker = r"^CE_DEVELOPMENT_BUILD_SUCCESS " + target + r" [1-9][0-9]*\s*$"
    if not re.search(marker, text, re.M) or re.search(r"error CS\d+|Caught fatal signal|BuildFailedException", text):
        raise ValueError("Missing build success marker or fatal build error")
    return {"commit": sha, "target": target, "editor": PIN, "revision": REVISION,
            "executable_sha256": check_executable(executable, target),
            "log_sha256": log_hash, "provenance_sha256": digest(provenance)}
