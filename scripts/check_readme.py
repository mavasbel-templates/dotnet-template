#!/usr/bin/env python3
"""README asset/section gate: required sections present, relative links and
images resolve, and every diagram SVG has a Draw.io source with an embedded
model and passes the box check."""
import os
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
README = ROOT / "README.md"
SECTIONS = [
    "Overview",
    "Architecture",
    "Request flow",
    "Quickstart",
    "Configuration",
    "Tests and gates",
    "Extension recipe",
    "Use recommendations",
    "Troubleshooting",
    "License",
]
BOX_CHECK = Path(os.environ.get("XDG_CONFIG_HOME", str(Path.home() / ".config"))) / "opencode/skills/coding-diagrams/scripts/box_check.py"

text = README.read_text(encoding="utf-8")
findings = []

headings = {line.strip().lower() for line in text.splitlines() if line.startswith("#")}
for section in SECTIONS:
    if not any(section.lower() in heading for heading in headings):
        findings.append(f"README.md: missing section '{section}'")

links = re.findall(r"!?\[[^\]]*\]\(([^)]+)\)", text)
for target in links:
    if target.startswith(("http://", "https://", "#", "mailto:")):
        continue
    path = (ROOT / target.split("#", 1)[0]).resolve()
    if not path.exists():
        findings.append(f"README.md: broken relative link '{target}'")
    elif target.endswith(".drawio.svg"):
        source = Path(str(path)[:-4])
        if not source.exists():
            findings.append(f"README.md: missing diagram source for '{target}'")
        elif path.stat().st_mtime < source.stat().st_mtime:
            findings.append(f"README.md: SVG older than source '{target}'")
        else:
            svg = path.read_text(encoding="utf-8", errors="replace")
            if svg.count("content=") != 1:
                findings.append(f"README.md: SVG must embed exactly one source '{target}'")
            if BOX_CHECK.exists():
                result = subprocess.run([sys.executable, str(BOX_CHECK), str(source)], capture_output=True, text=True)
                if result.returncode != 0 or result.stdout.strip() != "ok":
                    findings.append(f"README.md: box check failed for '{target}': {result.stdout.strip()} {result.stderr.strip()}".strip())

if findings:
    for finding in findings:
        print(finding, file=sys.stderr)
    print(f"readme check: {len(findings)} findings")
    sys.exit(1)
print("readme check: ok")
