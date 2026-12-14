# Live test cases — EF Core SQLite adapter

Proves the production `Infrastructure` `CatalogStore` adapter against a real SQLite
database in an explicitly authorized local test environment. Adapter/port binding:
`/Users/mavasbel/Dev/repos/dotnet-showcase/src/Infrastructure/CatalogStore.cs`
(node `Infrastructure`) implementing the `Application` `ICatalogStore` port.
Dependency: SQLite file in a run-owned temp directory (EF Core + Microsoft.Data.Sqlite
versions TBD — builder verifies at restore). No fake may substitute for any case below.

## Dependency round-trip notebook

| Step or case | Actual dependency action | Exact observable oracle |
|---|---|---|
| Positive round trip | Insert ("saw", 250) via production adapter; read back by id | Same name, priceTicks 250, store-assigned id > 0, createdAt round-trips exactly |
| List order | Insert three rows; list through adapter | Id-ascending order, count 3 |
| Missing row | Read unused id | Port not-found error, distinct from access denial |
| Constraint rejection | Insert row violating NOT NULL name via authorized raw writer | Store rejects; adapter maps to controlled dependency-data error; zero partial rows |
| Negative price | Insert priceTicks -1 via raw writer | CHECK violation rejected; totals unchanged |
| Deadline | Run a read under an approved bounded-delay fault route (or record blocked) | Timeout port error within configured deadline + tolerance |
| Cancellation | Cancel an active read | Cancelled result; no open connection remains |

Missing authorization, cost cap (local file: negligible), and deadline values are bound
by the plan before the run; missing authorization stops the run. A fault the local
environment cannot safely produce is reported blocked with evidence, never faked.

## Required data, fixtures and oracles

Synthetic names/prices; run-specific database filename; independent row-count queries
after each case. Dependency version and sanitized connection identifiers recorded; no
credentials exist for a local file. Malformed-row case: first prove the valid insert
succeeds, then independently verify the malformed fixture exists before adapter read.

## Isolation and cleanup

All files under the run-owned temp directory; manifest tracks every created file.
Teardown closes connections, deletes owned files, and re-queries to prove zero owned
rows/files and zero open connections. SQLite `*.db*` files are gitignored residue.

## Required diagrams

None new in this document: adapter → port → SQLite file is shown in the owning
architecture diagram (host document `2026-12-13-19-10-architecture-tree.md`).
Round-trip ordering adds no new module.

## Project-command bindings and binary gates

Commands unbound at design time; the dependency owner binds identity preflight, live
runner, resource inventory, and cleanup commands with absolute working directories,
environment allowlist, selectors, reports, and approved cost/deadline values. Pass:
verified test database path, all selected cases pass, no skipped required faults
without a named blocker, exact row/error assertions, zero owned resources/connections,
exit 0. Unit/component green never replaces these gates.

## Diagrams

| File | Kind | Title | Parent | Embed |
|---|---|---|---|---|
| none (adapter boundary shown in host architecture diagram) | — | — | 2026-12-13-19-10-architecture-tree.md | host: 2026-12-13-19-10-architecture-tree.md |
