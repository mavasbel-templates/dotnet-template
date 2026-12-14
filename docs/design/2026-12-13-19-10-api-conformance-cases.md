# API conformance cases — Catalog HTTP contract

Verifies the public request/response boundary against approved contract revision 0.1.0
(`2026-12-13-19-10-http-api.openapi.yaml`, operations `listItems`, `createItem`,
`getItem`, `health`), including failures and side effects. This API is anonymous:
no authentication scheme exists, so there are no 401 cases; undocumented statuses are
failures, not extensions.

## Wire example and conformance matrix

```text
Request: POST /items
Content-Type: application/json
Body: {"name":"saw","priceTicks":250}

Expected response: 201
Location: /items/1
Body: {"id":1,"name":"saw","priceTicks":250,"createdAt":"2026-12-13T19:00:00Z"}
```

| Variation | Contract result | Persistence oracle |
|---|---|---|
| Valid create | 201, `Location: /items/{id}`, exact `CatalogItem` schema | One owned row with posted fields |
| Blank name | 400, error names `name` | Zero rows |
| Name over 200 chars | 400, error names `name` | Zero rows |
| Negative priceTicks | 400, error names `priceTicks` | Zero rows |
| Extra JSON field | 400 (contract: `additionalProperties: false`) | Zero rows |
| Malformed JSON | 400, error representation | Zero rows |
| Unsupported media type (text/plain) | 415 or 400 per framework mapping — bound at build; documented before claiming | Zero rows |
| Get existing | 200, exact schema, field names `id,name,priceTicks,createdAt` | Store unchanged |
| Get unknown id | 404, error representation | Store unchanged |
| Get id 0 / negative | 400, error representation | Store unchanged |
| List after seeding three | 200, three items in id-ascending order | Three owned rows |
| Health probe | 200, `{"status":"ok"}` | Store and catalog untouched |

Method companion: POST to `/health` and DELETE to `/items` must be rejected per the
contract's allowed-method metadata with zero created rows and zero side effects.
Pagination: inapplicable — contract revision 0.1.0 defines `listItems` as an
unpaginated id-ordered array (five-seed traversal with concatenated-identity comparison
applies to the full list instead: seed five, compare all five identities in order, no
duplicates/omissions/foreign rows). Cursor pagination is not invented here; adding it
requires a contract revision.

## Required data, fixtures and oracles

Schema, error catalogue, and size limits bound to the openapi file above. Synthetic
identity, empty per-run store, fixed clock, raw request/response capture (no
credentials exist on this API). Compare status, required/forbidden headers, body types,
extra-field policy, and independent row counts. Negative control: replay the valid
create with a tampered `priceTicks` type (string) and require 400 — a 201 would prove
the assertion observes rather than detects.

## Isolation and cleanup

Run-specific store (temp SQLite file); stop request workers; delete owned rows; verify
zero owned records and zero active workers after the run.

## Required diagrams

None new in this document: caller → Web inbound adapter → Application port →
`ICatalogStore` → adapter is shown in the owning architecture diagram (host document
`2026-12-13-19-10-architecture-tree.md`). Validation/rejection paths add no new module.

## Project-command bindings and binary gates

Commands unbound until the API owner records the exact conformance runner, contract
revision input (0.1.0), operation selector, absolute working directory, report output,
and cleanup checker. Pass: every matrix row and selected boundary passes, zero
undocumented status/schema/header deviations, exact side-effect counts, cleanup finds
zero residue, commands exit 0. Scenario tags map to component/live/e2e tests; tier gates
stand.

## Diagrams

| File | Kind | Title | Parent | Embed |
|---|---|---|---|---|
| none (call path shown in host architecture diagram) | — | — | 2026-12-13-19-10-architecture-tree.md | host: 2026-12-13-19-10-architecture-tree.md |
