"""Validate existing private build evidence against an explicitly expected SHA."""
import argparse
import json
import sys
from evidence import verify_build, TARGETS

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--commit", required=True)
    parser.add_argument("--target", required=True, choices=sorted(TARGETS))
    parser.add_argument("--provenance", required=True)
    parser.add_argument("--executable", required=True)
    parser.add_argument("--log", required=True)
    args = parser.parse_args()
    try:
        summary = verify_build(args.provenance, args.executable, args.log, args.commit, args.target)
        print(json.dumps(summary, indent=2))
    except (OSError, KeyError, TypeError, ValueError):
        print("Build evidence rejected. Inspect private inputs locally.", file=sys.stderr)
        return 1
    return 0

if __name__ == "__main__":
    sys.exit(main())
