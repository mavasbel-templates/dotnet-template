# Unit test cases — CatalogItem validation

Proves every branch of catalog-item validation in process, without I/O.
Bound unit: `Domain` catalog validation (planned path
`/Users/mavasbel/Dev/repos/dotnet-showcase/src/Domain/CatalogItem.cs`,
node `Domain`). Inputs: candidate `name` string, `priceTicks` long, `createdAt` instant.
Output: valid item or a named field error; the input is never mutated. Stateless:
no clock, network, files, or datastore inside the unit (instants passed explicitly).

## Branch ledger

| # | name | priceTicks | createdAt | Exact result | Mutation killed |
|---|---|---|---|---|---|
| U1 | "saw" | 250 | 2026-12-13T19:00:00Z | valid item ("saw", 250, instant) | — (success baseline) |
| U2 | "" | 250 | instant | `name` error (empty); input unchanged | Removed empty check |
| U3 | "   " | 250 | instant | `name` error (blank); input unchanged | Blank collapsed to valid |
| U4 | 201-char name | 250 | instant | `name` error (too long); input unchanged | Changed limit 200 → 201 |
| U5 | 200-char name | 250 | instant | valid (boundary) | Off-by-one at limit |
| U6 | "saw" | -1 | instant | `priceTicks` error (negative); input unchanged | Removed >= 0 check |
| U7 | "saw" | 0 | instant | valid (boundary) | Changed > 0 to >= 0 |
| U8 | "saw" | 250 | unparsable instant | `createdAt` error; input unchanged | Removed instant-validity check |
| U9 | "saw" | 250 | future instant +1h | `createdAt` error (future); input unchanged | Removed future guard |
| U10 | "saw" | max-int64 | instant | valid (upper boundary; no overflow — ticks are int64) | Overflow/wrap replacement |
| U11 | "" | -5 | bad instant | all three field errors reported together | Short-circuit hiding later errors |

No timeout/cancellation: the unit accepts no asynchronous event (recorded, not omitted).

## State invariants across sequences

Validation is stateless; invariant: every rejection leaves inputs unchanged and reports
all failing fields (U11). Replay U2→U7→U1 on one input holder: first two reject with
unchanged input, third validates — proving rejection carries no state into later calls.

## Required data, fixtures and oracles

Immutable input literals; expected values authored from this ledger, never derived from
the function under test. Oracle: exact valid item or exact field-error set plus
input-unchanged assertion. Negative control: submit U4 with a 201-char name to a
 deliberately weakened fixture expecting validity — the assertion must fail, proving the
oracle detects the defect.

## Isolation and cleanup

New values per test; zero I/O; zero pending tasks/globals. Reversed-order rerun gives
identical results.

## Required diagrams

None for this stateless unit: the branch ledger fully describes it. Host design diagrams
are unaffected.

## Project-command bindings and binary gates

Commands unbound at design time (no source tree yet); the plan binds exact unit,
coverage, mutation, order-independence, and I/O-detection commands with absolute working
directory, source-file inventory, selectors, and report paths. Required: exit 0, all 11
ledger rows passing, zero I/O, zero missing scenarios, 100% line and branch coverage
over all assigned `src/Domain` files including unloaded files, 100% unit mutation score
(killed + timeout) / (killed + timeout + survived + no coverage). Equivalent exclusions
require inline proof; a nonempty mutation scope is required. Diagram checks: none
selected (no diagram in this document).

## Diagrams

| File | Kind | Title | Parent | Embed |
|---|---|---|---|---|
| none | — | — | — | none: stateless unit; branch ledger is the oracle |
