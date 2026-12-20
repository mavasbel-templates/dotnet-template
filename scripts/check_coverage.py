#!/usr/bin/env python3
"""Fail unless every cobertura report under the given directory shows
100 % line rate and 100 % branch rate."""
import glob, sys, xml.etree.ElementTree as ET

reports = glob.glob(sys.argv[1] + "/**/coverage.cobertura.xml", recursive=True)
if len(reports) != 1:
    print(f"coverage reports: expected 1, found {len(reports)}")
    sys.exit(1)
root = ET.parse(reports[0]).getroot()
line = float(root.get("line-rate", "0"))
branch = float(root.get("branch-rate", "0"))
print(f"line={line * 100:.2f} branch={branch * 100:.2f}")
if line < 1.0 or branch < 1.0:
    sys.exit(1)
