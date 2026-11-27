#!/usr/bin/env python3
"""Merge tools/unity/manifest.additions.json into Packages/manifest.json (idempotent).

Usage: python tools/unity/merge_manifest.py [--phases M0,M1] [--dry-run]
Only packages whose 'phase' is listed are added. Existing entries are updated to the pinned version.
"""
import argparse
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--phases", default="M0,M1")
    ap.add_argument("--dry-run", action="store_true")
    args = ap.parse_args()
    phases = {p.strip() for p in args.phases.split(",") if p.strip()}
    manifest_path = ROOT / "Packages" / "manifest.json"
    if not manifest_path.exists():
        print(f"ERROR: {manifest_path} missing - create the Unity project first (tools/setup/create_unity_project.ps1)")
        return 2
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    additions = json.loads((ROOT / "tools" / "unity" / "manifest.additions.json").read_text(encoding="utf-8"))
    deps = manifest.setdefault("dependencies", {})
    changed = []
    for pkg in additions["packages"]:
        if pkg["phase"] not in phases:
            continue
        if deps.get(pkg["name"]) != pkg["version"]:
            changed.append(f"{pkg['name']}: {deps.get(pkg['name'], '-')} -> {pkg['version']}")
            deps[pkg["name"]] = pkg["version"]
    manifest["dependencies"] = dict(sorted(deps.items()))
    for line in changed or ["(no changes)"]:
        print(line)
    if not args.dry_run and changed:
        manifest_path.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8", newline="\n")
    return 0


if __name__ == "__main__":
    sys.exit(main())
