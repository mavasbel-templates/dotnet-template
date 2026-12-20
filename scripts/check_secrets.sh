#!/usr/bin/env bash
# Secret-scan + path/PII gate: zero findings required.
# Walks an explicit file list so build state (bin/obj/.git/worktrees/StrykerOutput/
# TestResults) and this gate's own pattern literals are never scanned.
# Works on BSD and GNU grep.
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"
SECRET_RE='(ghp_[A-Za-z0-9]{20,}|gho_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,}|sk-[A-Za-z0-9]{20,}|AKIA[0-9A-Z]{16}|xox[bap]-[A-Za-z0-9-]{10,}|-----BEGIN [A-Z ]*PRIVATE KEY-----)'
PATH_RE='/Users/[a-z]|/private/|/home/[a-z]'
fail=0

list_files() {
	find . \( -name .git -o -name bin -o -name obj -o -name worktrees -o -name StrykerOutput -o -name TestResults \) -prune -o \
		-type f \( -name '*.cs' -o -name '*.cshtml' -o -name '*.csproj' -o -name '*.props' \
		-o -name '*.sln' -o -name '*.json' -o -name '*.md' -o -name '*.yml' \
		-o -name '*.sh' -o -name '*.example' -o -name '*.runsettings' -o -name 'Dockerfile' \
		-o -name '.gitignore' -o -name 'LICENSE' \) \
		! -name 'check_secrets.sh' -print
}

# scan <regex> <label>: returns 1 when any file matches.
scan() {
	local re="$1" label="$2" f hits found=0
	while IFS= read -r f; do
		if hits="$(grep -En "$re" "$f")"; then
			printf '%s:%s\n' "$f" "$hits" >&2
			found=1
		fi
	done < <(list_files)
	if [ "$found" -ne 0 ]; then
		echo "${label} PRESENT" >&2
		return 1
	fi
	return 0
}

if ! scan "$SECRET_RE" "SECRET FINDINGS"; then
	fail=1
fi
if ! scan "$PATH_RE" "ABSOLUTE-PATH FINDINGS"; then
	fail=1
fi
if [ "$fail" -eq 0 ]; then
	echo "secrets check: ok"
fi
exit "$fail"
