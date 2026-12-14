# Component test cases — Catalog feature

Verifies catalog create/get/list through the inbound port with real `Domain` +
`Application` logic and a recording fake at the `ICatalogStore` outbound port.
Planned paths: `/Users/mavasbel/Dev/repos/dotnet-showcase/src/Application/*`
(node `Application`), fake in `tests/component` implementing the existing port only.
No real database, network, or filesystem.

## Port script and interaction ledger

Fixed clock `2026-12-13T19:00:00Z`; synthetic identities; deterministic ids.

| Case | Fake store response | Inbound result and interaction oracle |
|---|---|---|
| Create valid | Insert assigns id 1 | 201-equivalent valid item (id 1, "saw", 250); exactly one store write containing ("saw", 250) |
| Create invalid | Must not be called | Named field error; zero store calls |
| Get existing | Stored (1, "saw", 250) | Item returned; exactly one store read of id 1 |
| Get unknown id | Not found | Not-found error; exactly one read, zero writes |
| List seeded | Stored ids 1, 2, 3 | All three in Id-ascending order; exactly one list call |
| List empty | Zero rows | Empty list; exactly one list call |
| Malformed stored row | Row with blank name | Dependency-data error, no item fabricated; read counted, zero writes |
| Store failure | Throw on write | Retryable dependency error; zero success observations |
| Cancelled before write | Cancellation observed | Cancelled result; no write call completes |

## Required data, fixtures and oracles

Use-case rule and port contract bound by the path/node rows above. Expected fields and
call order come from the approved OpenAPI contract
(`2026-12-13-19-10-http-api.openapi.yaml`), not from fake internals. Fresh
call-recording fake per case; unexpected fake calls are rejected, never defaulted.
Negative control: a fake returning a duplicate id must fail the list-ordering assertion,
proving the oracle detects ordering defects.

## Isolation and cleanup

In-memory state unique per test; no live I/O. Teardown drains spawned tasks and resets
port scripts; oracle: zero pending tasks, zero unexpected calls, zero unused required
responses even on assertion failure.

## Required diagrams

None new in this document: the component boundary (inbound port → Application/Domain →
`ICatalogStore` fake) is shown in the owning architecture diagram
(`2026-12-13-19-10-architecture-tree.drawio.svg`, host document
`2026-12-13-19-10-architecture-tree.md`). Per-case sequences add no new module; the
interaction ledger is the oracle.

## Project-command bindings and binary gates

Commands unbound at design time; the component owner records exact runner, feature tags,
absolute working directory, report path, I/O guard, and task-leak checker. Pass: all
cases and interaction assertions pass, unexpected calls 0, live I/O 0, pending tasks 0,
scenario-granularity missing count 0, exit 0. Fake-based green is not live verification.
Coverage/mutation gates apply at unit/e2e tiers, not here.

## Diagrams

| File | Kind | Title | Parent | Embed |
|---|---|---|---|---|
| none (boundary shown in host architecture diagram) | — | — | 2026-12-13-19-10-architecture-tree.md | host: 2026-12-13-19-10-architecture-tree.md |
