# Architecture and dependency tree — DotNetShowcase

Assigns every catalog behavior to a module and proves dependency direction before implementation.

Linked sibling drafts (same `docs/design/` timestamp `2026-12-13-19-10-`):
product tree — `2026-12-13-19-10-product-tree.md` (sibling agent, not yet on desk at authoring time);
UI experience — sibling UX draft (same timestamp prefix).
This document owns module allocation only and repeats no behavior definitions.

![2026-12-13-19-10-architecture-tree](2026-12-13-19-10-architecture-tree.drawio.svg)

## Selection and system boundary

Selected because the showcase adds new responsibilities (catalog CRUD over HTTP + Razor page),
new dependencies (EF Core SQLite, Serilog), and a composition root. Runtime entry points:
ASP.NET Core Minimal API (`/items`, `/items/{id}`, `/health`) and one Razor catalog page,
both served by the Web project. External systems: SQLite file database, Serilog log sinks
(stdout/file). Existing module evidence: none — `ls /Users/mavasbel/Dev/repos/dotnet-showcase`
shows only `docs`; `src/` and `tests/` do not exist yet, so all source paths below are planned.
Excluded subsystems: authentication, pagination, multi-entity relations (none — single entity).

## Node allocation

| Exact node name | Parent | Kind | Responsibility | Absolute source path | Use case | Unit/E2E source scope |
|---|---|---|---|---|---|---|
| Domain | — | core | CatalogItem entity + validation rules; depends on nothing | /Users/mavasbel/Dev/repos/dotnet-showcase/src/Domain | Create/get/list catalog item | unit: all files under src/Domain |
| Application | — | port | Use-case orchestration + inbound/outbound port interfaces (`ICatalogStore`, use-case handlers); argument/return types are abstractions | /Users/mavasbel/Dev/repos/dotnet-showcase/src/Application | Create/get/list catalog item | unit: pure orchestration helpers (if any); e2e via composition root |
| Infrastructure | — | adapter | Outbound adapters only: EF Core `CatalogStore`, Serilog logging setup | /Users/mavasbel/Dev/repos/dotnet-showcase/src/Infrastructure | Persisted catalog reads/writes | e2e: adapter files; live: EF Core round trip |
| Web | — | adapter + composition root | Inbound adapter (Minimal API endpoints, Razor page) + the single composition root that wires ports to adapters and builds `WebApplication` | /Users/mavasbel/Dev/repos/dotnet-showcase/src/Web | HTTP catalog surface, health, catalog page | e2e: endpoints + page |

Test projects (xUnit): `/Users/mavasbel/Dev/repos/dotnet-showcase/tests/unit`,
`tests/component`, `tests/live`, `tests/e2e`. NuGet via Central Package Management
(`Directory.Packages.props` + `packages.lock.json` per project); package versions TBD —
verifier: builder agent at plan execution; recorded as unknown below.

## Allowed dependency edges

| Source | Target | Direction | Reason | Forbidden reverse |
|---|---|---|---|---|
| Web | Application | compile + runtime | Endpoints call use cases through inbound ports | Application → Web (port layer never knows HTTP/Razor) |
| Application | Domain | compile + runtime | Use cases apply entity rules | Domain → Application or any adapter (core depends on nothing) |
| Infrastructure | Application | compile (implements `ICatalogStore`) | Outbound adapter implements outbound port | Application → Infrastructure (no EF Core/Serilog type in ports) |
| Infrastructure | SQLite file | runtime | EF Core persists CatalogItem rows | — (external system, file gitignored: `*.db*`) |
| Web | Infrastructure, Domain, Application | compile, composition root only (`Program.cs`) | Single wiring point constructs adapters and registers ports | Any wiring outside `src/Web/Program.cs` |
| tests/* | ports + fakes | compile | Fakes implement existing ports only | New test-only abstraction (rejected) |

No processes, queues, caches, or stores beyond the SQLite file: no use case or measured
constraint justifies one. Price is stored as integer ticks (`PriceTicks INTEGER NOT NULL`);
no float/decimal crosses any port.

## Dependency and allocation gates

Tool bindings are unbound at design time (no source tree yet): the plan binds the
repository dependency checker and the scenario-granularity checker with absolute working
directory, exact command, definition path:line, and expected exit/report before approval.
Required results at build: exit 0, zero forbidden edges, zero unassigned modules/use cases,
unloaded files counted as 0% in coverage scope. Diagram gate commands and results are in
the Verification section below.

## Negative requirements

Rejected: core imports from adapters; adapter hierarchies beyond a port (one module per
port); test-only abstractions; speculative extension points (no repository generic
abstraction, no caching hook, no plugin point — each lacks a use case); modules without
product justification. Denied entry, malformed dependency data, cancellation, timeout,
and failed wiring are tested through the assigned ports (see tier scenario documents).
Memory laws apply to all production code: no `bool | X | None`-style nullable public
parameters, no coverage pragmas (`no cover`); every public parameter is a validated
abstraction type. SQLite `*.db*` files are gitignored and never committed.

## Decision evidence

Inspected: `/Users/mavasbel/Dev/repos/dotnet-showcase` tree (docs only, no `src/`,
not a git repository — `git status` fails; evidence in session scratch on request).
Alternatives rejected: single-project layout (rejected: hides port boundaries, untestable
without HTTP); generic repository/UoW abstraction (rejected: one entity, speculative).
Unknowns with owners: package versions (builder agent verifies at restore);
product-tree behavior ids (sibling product agent — coordinate before plan approval).

## Data model pointer

The persisted shape is defined in `2026-12-13-19-10-data-model.md`; its diagram is:

![2026-12-13-19-10-architecture-tree-data-model-catalog](2026-12-13-19-10-architecture-tree-data-model-catalog.drawio.svg)

## Verification

Box check `ok`; both SVGs newer than sources with embedded-source count 1 each;
embed/link target checks exit 0. Exact commands and outputs recorded in scratch and
summarized in the return report.

## Diagrams

| File | Kind | Title | Parent | Embed |
|---|---|---|---|---|
| 2026-12-13-19-10-architecture-tree.drawio | architecture | Architecture: DotNetShowcase | — | ![2026-12-13-19-10-architecture-tree](2026-12-13-19-10-architecture-tree.drawio.svg) |
| 2026-12-13-19-10-architecture-tree-data-model-catalog.drawio | data model | Data model: Catalog | — | ![2026-12-13-19-10-architecture-tree-data-model-catalog](2026-12-13-19-10-architecture-tree-data-model-catalog.drawio.svg) |
