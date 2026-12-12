"""Reject absent, empty, failed, skipped or inconsistent NUnit test reports."""
import sys
import xml.etree.ElementTree as ET
from pathlib import Path


def validate_report(path):
    report = ET.parse(path).getroot()
    if report.tag != "test-run":
        raise ValueError("Expected NUnit test-run")
    counts = {k: int(report.attrib[k]) for k in ("total", "passed", "failed", "skipped", "inconclusive")}
    cases = report.findall(".//test-case")
    if (report.get("result") != "Passed" or counts["total"] <= 0
            or counts["passed"] != counts["total"]
            or any(counts[k] for k in ("failed", "skipped", "inconclusive"))
            or len(cases) != counts["total"]
            or any(c.get("result") != "Passed" for c in cases)):
        raise ValueError("NUnit run incomplete or unsuccessful")
    return counts["total"]


if __name__ == "__main__":
    try:
        count = validate_report(Path(sys.argv[1]))
        print(f"NUnit: {count} passed")
    except (OSError, ValueError, KeyError, ET.ParseError, IndexError) as exc:
        print(f"NUnit validation failed: {type(exc).__name__}", file=sys.stderr)
        sys.exit(1)
