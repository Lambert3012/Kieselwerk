#!/usr/bin/env python3
"""Summarise a Unity Editor/Player log: compile errors, exceptions, warnings, licence problems.

Usage: python tools/parse_unity_log.py <logfile> [--max 30]
Exit code: 0 = no errors, 1 = errors found, 2 = log missing.
"""
import argparse
import re
import sys
from pathlib import Path

PATTERNS = [
    ("compile_error", re.compile(r"error CS\d{4}")),
    ("exception", re.compile(r"^\w*(Exception|Error):", re.M)),
    ("licence", re.compile(r"(No valid Unity Editor license|License activation|licen[cs]e.*(fail|invalid|not found))", re.I)),
    ("safe_mode", re.compile(r"Safe Mode", re.I)),
    ("build_failed", re.compile(r"(Build Failed|BuildFailedException|Error building Player)", re.I)),
    ("package_error", re.compile(r"(An error occurred while resolving packages|Cannot resolve package)", re.I)),
]
WARN = re.compile(r"warning CS\d{4}")
IGNORE = [re.compile(p) for p in (
    r"Curl error 42",                     # cancelled web requests during shutdown
    r"Licensing::Module",                 # verbose licensing chatter (real failures caught above)
)]


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("log")
    ap.add_argument("--max", type=int, default=30)
    a = ap.parse_args()
    p = Path(a.log)
    if not p.exists():
        print(f"log not found: {p}")
        return 2
    lines = p.read_text(encoding="utf-8", errors="replace").splitlines()
    found: dict[str, list[str]] = {}
    warnings = set()
    for ln in lines:
        if any(i.search(ln) for i in IGNORE):
            continue
        for kind, rx in PATTERNS:
            if rx.search(ln):
                found.setdefault(kind, [])
                if ln.strip() not in found[kind]:
                    found[kind].append(ln.strip())
        if WARN.search(ln):
            warnings.add(ln.strip())
    print(f"Unity log: {p} ({len(lines)} lines)")
    if not found:
        print(f"  OK - no errors ({len(warnings)} compiler warnings)")
    for kind, items in found.items():
        print(f"  {kind}: {len(items)}")
        for it in items[: a.max]:
            print(f"    {it[:240]}")
    for w in sorted(warnings)[: a.max]:
        print(f"  warning: {w[:240]}")
    return 1 if found else 0


if __name__ == "__main__":
    sys.exit(main())
