#!/usr/bin/env bash
# Scenario-granularity gate for DotNetShowcase (Step 3 scaffold).
# Greps test sources for scenario ids and reports the missing count.
# Exit 0 only when the missing count is 0.
#
# Id sources (read-only design docs, docs/design/2026-12-13-19-10-*):
#   U1-U11   unit-test-cases.md branch ledger (11 rows)            -> tests/unit
#   C1-C9    component-test-cases.md interaction ledger (9 rows)   -> tests/component
#   L1-L7    live-test-cases.md round-trip notebook (7 rows)       -> tests/live
#   E1-E9    e2e-use-case.md journeys UC-1..UC-3 (E1-E3) plus
#            e2e-negative-cases.md failure campaign (E4-E9)        -> tests/e2e
#   API1-API14 api-conformance-cases.md matrix (12 rows, API1-API12),
#            method companion (API13), five-seed traversal (API14) -> tests/e2e
#   INT1-INT7 data-integrity-cases.md schedules (6 rows, INT1-INT6)
#            plus corruption-recovery case (INT7)                  -> tests/live
#   UI1-UI10 ui-interaction-cases.md transition script (10 rows)   -> tests/e2e
#   A11Y1-A11Y6 accessibility-cases.md task transcript (6 rows)    -> tests/e2e
# N/A (documented, never expected): E2E malformed-dependency-result row is
# explicitly omitted in e2e-negative-cases.md (no text wire format to corrupt).
#
# Rule: while a tier's owning suite has no test files (*.cs with [Fact]/[Theory]),
# its ids are EXPECTED-MISSING (reason: suite lands in Step 4/5/6) and do not
# count as missing. Once the suite exists, every absent id counts as MISSING.
set -u
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

suite_has_tests() {
  grep -rlE '\[(Fact|Theory)' --include='*.cs' "$1" 2>/dev/null | grep -qv '^$'
}

check_tier() { # $1 = label, $2 = suite dir, $3.. = expected ids
  local label="$1" dir="$2"; shift 2
  local has_tests=0
  if [ -d "$ROOT/$dir" ] && suite_has_tests "$ROOT/$dir"; then has_tests=1; fi
  local id status state
  for id in "$@"; do
    if printf '%s\n' "$present_all" | grep -qx "$id"; then
      echo "FOUND $label $id"
    else
      if [ "$has_tests" -eq 0 ]; then
        echo "EXPECTED-MISSING $label $id (reason: suite lands in Step 4/5/6)"
      else
        echo "MISSING $label $id"
        MISSING=$((MISSING + 1))
      fi
    fi
  done
}

MISSING=0
# Collect every scenario tag present in any test source once.
present_all="$(grep -rhoE '\b(U[0-9]+|C[0-9]+|L[0-9]+|E[0-9]+|API[0-9]+|INT[0-9]+|UI[0-9]+|A11Y[0-9]+)\b' \
  --include='*.cs' "$ROOT/tests" 2>/dev/null | sort -u || true)"

check_tier U tests/unit U1 U2 U3 U4 U5 U6 U7 U8 U9 U10 U11
check_tier C tests/component C1 C2 C3 C4 C5 C6 C7 C8 C9
check_tier L tests/live L1 L2 L3 L4 L5 L6 L7
check_tier E tests/e2e E1 E2 E3 E4 E5 E6 E7 E8 E9
check_tier API tests/e2e API1 API2 API3 API4 API5 API6 API7 API8 API9 API10 API11 API12 API13 API14
check_tier INT tests/live INT1 INT2 INT3 INT4 INT5 INT6 INT7
check_tier UI tests/e2e UI1 UI2 UI3 UI4 UI5 UI6 UI7 UI8 UI9 UI10
check_tier A11Y tests/e2e A11Y1 A11Y2 A11Y3 A11Y4 A11Y5 A11Y6

echo "missing count: $MISSING"
[ "$MISSING" -eq 0 ]
