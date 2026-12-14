# Data integrity cases — Catalog store

Proves committed catalog state preserves named invariants under retries, concurrent
writes, and interrupted transactions. Store: SQLite file via EF Core (`CatalogStore`,
node `Infrastructure`); schema authority `2026-12-13-19-10-data-model.md`.
Single entity `CatalogItem(Id, Name, PriceTicks, CreatedAt)` — no ledger; invariants
are uniqueness, domain enforcement, and exactly-once insert per request.

## Invariant ledger and schedules

| Schedule | Operations in order | Required final oracle |
|---|---|---|
| Successful commit | Insert ("saw", 250) | One row, id > 0, row count 1 |
| Duplicate id replay | Insert; replay insert forcing the same Id | Conflict/store rejection; still one row, original unchanged |
| Null-name attempt | Insert with NULL name via authorized raw writer | Rejected (NOT NULL); row count 0 |
| Negative-price attempt | Insert priceTicks -1 via raw writer | Rejected (CHECK >= 0); row count 0 |
| Oversized-name attempt | Insert 201-char name via raw writer | Rejected (contract + store domains); row count 0 |
| Concurrent inserts | Two writers each insert a distinct item against one file | Both commit with distinct ids; row count 2; no lost write |

## Constraint and corruption recovery cases

Each invariant binds to its enforcing constraint: PK uniqueness (store-generated Id),
`Name NOT NULL` + length domain, `CHECK (PriceTicks >= 0)`. Attempt violations through
an authorized raw writer; require the specified rejection, zero partial rows, and
unchanged row counts. No application-only validation is claimed as store enforcement.

In a separate disposable copy, deliberately corrupt one row's `PriceTicks` to -1 with an
approved fault fixture. The independent reconciliation query (`COUNT WHERE PriceTicks
< 0` plus full row-count compare against the pre-corruption digest) must report a
nonzero violation and block further writes; an ordinary read succeeding must not hide
it. Restore the copy from its known-good snapshot, rerun all invariant queries, and
verify exact snapshot digest, violation count 0, and one successful new insert. Record
the restore command and snapshot identity; never rewrite suspect history as cleanup.

## Required data, fixtures and oracles

Schema source: data-model document above; transaction boundary: one `SaveChanges` per
insert; isolation: SQLite write serialization with controlled loser error. Synthetic
names/prices, deterministic keys, a write barrier for the concurrent schedule, an
injectable failure at the commit boundary. Committed-state reads come from an
independent connection after transactions settle. Status codes alone are never oracles.

## Isolation and cleanup

Run-owned database namespace (temp directory, no shared records). Release barriers and
close connections on failure. Delete rows before removing the file using the approved
order; verify zero rows and zero open transactions/connections. Preserve failure
evidence separately from deleted state. Database files are gitignored residue.

## Required diagrams

None new in this document: the entity is shown in
`2026-12-13-19-10-architecture-tree-data-model-catalog.drawio.svg` (host document
`2026-12-13-19-10-architecture-tree.md`); the concurrent-insert serialization point is
the SQLite write lock recorded in the architecture edges. No new module exists to draw.

## Project-command bindings and binary gates

Commands unbound at design time; the data owner records exact setup, schedule-runner,
invariant-query, corruption-injection, restore, and cleanup commands with absolute
working directories, selectors, and report paths. Pass: every schedule matches its
oracle, each violation rejected, corruption detected before restore, restored digest
matches, violation/duplicate/negative counts 0, open transactions 0, cleanup rows 0,
each command exits 0. Scenario tags bind to unit/component/live/e2e tests; a fake
store proves nothing about live transactions.

## Diagrams

| File | Kind | Title | Parent | Embed |
|---|---|---|---|---|
| none (entity shown in host data-model diagram) | — | — | 2026-12-13-19-10-architecture-tree.md | host: 2026-12-13-19-10-architecture-tree.md |
