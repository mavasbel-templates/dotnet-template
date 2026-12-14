# E2E negative cases: DotNetShowcase catalog

Proves safe failure and recovery for each catalog use case through the real entry point, composition root, and store.

## Selection trigger

This record is selected beside the E2E use-case record because invalid input, unknown ids, and store failures can all reach the visitor. It binds `/Users/mavasbel/Dev/repos/dotnet-showcase/docs/design/2026-12-13-19-10-e2e-use-case.md` and the approved failure policy. The failure policy is unbound because no source exists yet; the verifier is the builder. Each omitted failure mode below carries a documented reason rather than an empty row.

## Failure campaign: catalog items

| Fault at boundary | Injection and evidence | User-visible oracle | State and recovery oracle |
|---|---|---|---|
| Positive control | Seed Atlas at price 10, then open the catalog and the item page | List shows Atlas once; item page shows Atlas at price 10 | Exactly one row exists |
| Invalid input | Submit a blank name with price 30 | 400 with field errors; the form stays editable | Zero rows; a valid correction succeeds |
| Unknown id | Open an item id never seeded | Empty 404 with no item data | Zero new rows; no other item is shown |
| Price boundary | Submit price -1 after the minimum-price rule is bound, TBD | Explicit 400 rejection naming the price rule | Zero rows; a valid correction succeeds |
| Malformed dependency result | Omitted: EF Core and SQLite have no text wire format the test can corrupt at this boundary | none, with reason stated | none, with reason stated |
| Dependency failure | Stop the store route using the approved fault control, TBD by the builder | Controlled 503 with a safe retry affordance and no internal stack | Retry after recovery returns the exact list with no duplicate rows |
| Timeout | Delay the store beyond the approved deadline, TBD by the architecture tree | Bounded failure with a safe retry affordance | Retry after recovery creates exactly one row for UC-2 and changes zero rows for UC-1 and UC-3 |
| Cancellation | Cancel the request mid-flight | Cancelled state with no later success delivered | No active transfer and no partial row |

## Required data, fixtures and oracles

Fixtures are the synthetic items Atlas, Beacon, and Cypress with fixed prices, each case using a run-owned database file and seed prefix. The approved size and deadline values are TBD; the verifier is the builder for sizes and the architecture tree for deadlines. Unknown limits block the price-boundary and timeout cases only, not the rest of the campaign. Absolute entry-point, composition-root, failure-policy, and fault-route paths are unbound until the builder implements them. Real dependencies with authorized fault controls are required; a port fake is not E2E evidence. The staging-object policy is that no staging object may outlive its request; the cleanup deadline is immediate at case end.

## Isolation and cleanup

Fault routes and access changes are limited to the run-owned database file. Restoration of the store route is registered before injection, and a failed restoration stops further cases. Cleanup restores routes, cancels transfers, deletes owned rows and files, and then runs the positive control again to prove health. Cleanup verifies zero active faults, zero active transfers, and zero owned rows; preexisting data is unchanged because the run never touches another database file.

## Required diagrams

The failure paths are shown in the sequence diagrams hosted in the E2E use-case document: the alt frame of Sequence: List items shows the store-failure path, the alt frame of Sequence: Create item shows the validation-failure path with zero rows written, and the alt frame of Sequence: Get item shows the unknown-id path. No state diagram is authored because the catalog item has no lifecycle states in the product tree: items are only created and read, never updated, deleted, or transferred.

## Project-command bindings and binary gates

The E2E and fault owner binds the exact baseline, injection, fault-observation, negative-runner, restoration, and inventory commands with absolute working directories, case tags, and evidence paths. These are unbound. Pass requires the control to succeed before and after, every selected rejection to be asserted by a runner exiting 0, expected side effects to match exactly, no late completion, restored-fault count 0, residue count 0, and granularity missing count 0. Every selected negative case runs inside the host E2E suite's own measurement, and the host suite still reports the exact coverage and mutation gates stated in the E2E use-case document; these negative cases supply failure evidence and never replace those gates.

The diagram gates are bound and were run from `/Users/mavasbel/Dev/repos/dotnet-showcase/docs/design`: fresh SVG with embedded source count 1, every referenced target exists, and the box check prints `ok`. Authoring this documentation performs no runtime coverage or mutation run because it changes documentation only.

## Diagrams

| File | Kind | Title | Parent | Embed |
|---|---|---|---|---|
| 2026-12-13-19-10-product-tree-sequence-list-items.drawio | Sequence | Sequence: List items | Product tree: DotNetShowcase | host: 2026-12-13-19-10-e2e-use-case.md |
| 2026-12-13-19-10-product-tree-sequence-create-item.drawio | Sequence | Sequence: Create item | Product tree: DotNetShowcase | host: 2026-12-13-19-10-e2e-use-case.md |
| 2026-12-13-19-10-product-tree-sequence-get-item.drawio | Sequence | Sequence: Get item | Product tree: DotNetShowcase | host: 2026-12-13-19-10-e2e-use-case.md |
