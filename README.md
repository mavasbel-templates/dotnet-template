# DotNetShowcase — Catalog template

[![ci](https://github.com/mavasbel-templates/dotnet-template/actions/workflows/ci.yml/badge.svg)](https://github.com/mavasbel-templates/dotnet-template/actions/workflows/ci.yml)
![license](https://img.shields.io/badge/license-Apache--2.0-blue)

A gated .NET 11 starter: anonymous catalog of items with integer-tick prices.
One Minimal JSON API plus two server-rendered Razor pages, backed by EF Core
on SQLite. It ships with hexagonal boundaries, pinned packages and lockfiles,
four test tiers, 100 % coverage and mutation gates, Docker, and CI.

Use it as a project template (`gh repo create --template`, or `dotnet new`), or
read it as a worked example of the structure and gates below.

- Repo: <https://github.com/mavasbel-templates/dotnet-template>
- License: Apache-2.0 (see [LICENSE](LICENSE))
- Design documents: [documentation index](#documentation-index)

## Overview

| Area | Included |
|---|---|
| Runtime | ASP.NET Core 11, Minimal API, Razor Pages |
| Domain | `CatalogItem` record, validation rules, result types |
| Persistence | EF Core 11 on SQLite with EF Core migrations under `src/Infrastructure/Migrations`, CHECK constraints, fresh connection per operation, 3-second command timeout |
| Validation | FluentValidation 12 in the Application layer |
| Logging | Serilog console sink, sole logging provider |
| Packaging | Central Package Management, exact pins, `packages.lock.json` per project, `--locked-mode` restore |
| UI | Dark OLED theme, inline CSS and SVG icons only (no external assets), accessible error summary |
| Tests | xUnit: unit, component, live (real SQLite and migrations), e2e (real host and migration startup) |
| Gates | format, warnings-as-errors build, architecture imports, 4 tiers, e2e coverage 100 % line+branch, mutation 100 % (unit+component), NuGet audit, scenario granularity, secrets scan, README asset/section check |
| Ops | `Dockerfile` (SDK build, non-root runtime, `/data` volume), GitHub Actions `ci` workflow |

## Architecture

Hexagonal ports and adapters. The Domain depends on nothing external. The
Application layer owns use cases and the outbound persistence port
`ICatalogStore` over the `CatalogItem` abstraction record. `Infrastructure`
implements that port with `EfCatalogStore`; its EF Core entity `CatalogItemRow`
and `CatalogDbContext` stay in Infrastructure and never leak into Domain or
Application. `src/Web/Program.cs` is the single composition root that wires
adapters to ports at runtime and applies pending EF Core migrations at startup.

![Class: catalog persistence and API](docs/design/2026-12-20-23-50-class-catalog.drawio.svg)

### Repository layout

| Path | Purpose |
|---|---|
| `src/Domain/` | `CatalogItem` (Id, Name, PriceTicks, CreatedAt), `Create` validation, result types |
| `src/Application/` | Use cases `CreateItem`, `GetItemById`, `ListItems`; `ICatalogStore` port; validator; dependency-error map |
| `src/Infrastructure/` | `CatalogDbContext`, `CatalogItemRow`, `EfCatalogStore`, EF Core migrations in `Migrations/`, Serilog wiring |
| `src/Web/` | Composition root `Program.cs`, `CatalogEndpoints.cs`, `FormIdempotency.cs`, `Pages/Items/*`, `Pages/Shared/_Layout.cshtml` |
| `tests/unit/` | Domain and Application in process, no I/O; `FakeCatalogStore` |
| `tests/component/` | Use cases with fakes at ports, one scenario per use case |
| `tests/live/` | EF Core store and constraints against a real SQLite file |
| `tests/e2e/` | Real composition root via `WebApplicationFactory`, one run-owned SQLite file per test |
| `docs/design/` | Design documents, scenarios, OpenAPI contract, draw.io diagrams and exports |
| `docs/plans/` | Delivery plans and their SHA-256 sidecars |
| `scripts/` | `check-granularity.sh`, `check_secrets.sh`, `check_architecture.sh`, `check_readme.py`, `check_coverage.py` |
| `.config/`, `.template.config/`, `.github/` | Stryker tool manifest, `dotnet new` template metadata, CI |
| `Directory.Build.props`, `Directory.Packages.props` | Shared TFM `net11.0`, lockfile enforcement, all package pins |

## Request flow

An API post and the Razor form share the same `CreateItem` use case. The
sequence diagram shows the success path and the validation-failure and
persistence-failure branches. A validation failure writes zero rows and
returns 400; a store failure returns 503 without internal details.

![Sequence: Create item](docs/design/2026-12-20-23-50-sequence-create-item.drawio.svg)

## Quickstart

Prerequisites: .NET SDK 11 (`dotnet --version` prints `11.x`). The repo uses
the SDK installed in `$HOME/.dotnet` if present.

```bash
export PATH="$HOME/.dotnet:$PATH" DOTNET_NOLOGO=1
dotnet tool restore
dotnet restore DotNetShowcase.sln --locked-mode
dotnet build DotNetShowcase.sln -warnaserror --no-restore
dotnet run --project src/Web
```

Startup calls `Database.Migrate()` and applies every pending migration from
`src/Infrastructure/Migrations`, so a fresh SQLite file receives the
`CatalogItems` schema automatically. The sample schema migration is
`InitialCreate`; its history is stored in `__EFMigrationsHistory`. To create a
new migration after changing `CatalogDbContext`, run:

```bash
dotnet ef migrations add <MigrationName> \
  --project src/Infrastructure/Infrastructure.csproj \
  --startup-project src/Web/Web.csproj \
  --output-dir Migrations
```

Open the UI at <http://localhost:5000/catalog> and the form at
<http://localhost:5000/catalog/new>. The API listens on the same origin.

Smoke check (fresh shell, database outside the repo):

```bash
export PATH="$HOME/.dotnet:$PATH" DOTNET_NOLOGO=1
SMOKE_DIR=$(mktemp -d)
export CATALOG_DB_PATH=$SMOKE_DIR/smoke.db ASPNETCORE_URLS=http://127.0.0.1:5999
dotnet run --project src/Web --no-build --no-launch-profile &
sleep 5
curl -s http://127.0.0.1:5999/health
curl -s http://127.0.0.1:5999/items
kill %1
rm -r "$SMOKE_DIR"
```

Expected bodies: `{"status":"ok"}` and `[]`.

## Use this template

### From GitHub

```bash
gh repo create my-app --template mavasbel-templates/dotnet-template --private --clone
cd my-app
```

Or press **Use this template → Create a new repository** on the repository
page. Private visibility avoids exposing your derived work by accident.

### Via `dotnet new`

`.template.config/template.json` declares short name `dotnet-showcase` and
source name `DotNetShowcase`.

```bash
git clone https://github.com/mavasbel-templates/dotnet-template /tmp/dotnet-template
dotnet new install /tmp/dotnet-template
dotnet new dotnet-showcase -n MyApp -o MyApp
```

`-n MyApp` replaces every `DotNetShowcase` occurrence (solution, projects,
namespaces, Dockerfile, README text). `dotnet new uninstall` removes it.

### After creating from the template

1. Rename namespaces, project files and package metadata if you want a name
   other than `DotNetShowcase`.
2. Replace the sample catalog (Domain `CatalogItem`, Application use cases,
   Infrastructure store, Web endpoints and pages) when your own use case is
   ready; keep the layer boundaries and the gate wiring.
3. Update the CI badge URL in this README to your repository.
4. Delete or rewrite the sample `docs/design/` content; keep the gate rules.
5. Run the whole gate locally, then push; CI repeats the same steps.

## API reference

Base URL: `ASPNETCORE_URLS` (default from launch profile, usually
`http://localhost:5000`). Anonymous, JSON only, no authentication.

| Method | Path | Success | Errors |
|---|---|---|---|
| GET | `/health` | 200 `{"status":"ok"}` | — |
| GET | `/items` | 200 array of items, oldest first | 503 store unavailable |
| POST | `/items` | 201 Created, `Location: /items/{id}`, body is the item | 400, 415, 503 |
| GET | `/items/{id}` | 200 item | 400 invalid id, 404 unknown id, 503 store unavailable |

Item shape: `{"id":1,"name":"Beacon","priceTicks":250,"createdAt":"2026-12-13T19:10:00.0000000+00:00"}`.
Prices are whole ticks of one minor currency unit or arbitrary unit; the
sample does not impose a currency.

Create an item:

```bash
curl -s -i -X POST http://localhost:5000/items \
  -H 'Content-Type: application/json' \
  -d '{"name":"Beacon","priceTicks":250}'
```

Read and list:

```bash
curl -s http://localhost:5000/items/1
curl -s http://localhost:5000/items
```

Error body is always `{"code":"...","message":"..."}`:

| Status | Codes | Cause |
|---|---|---|
| 400 | `malformed-json`, `unexpected-field`, `missing-field`, `invalid-type`, `validation-failed` | Body is not a JSON object, unknown field, missing or wrong-typed field, name outside 1–200 characters, negative or non-integer `priceTicks` |
| 400 | `invalid-id` | `id` is not an integer of 1 or more |
| 404 | `item-not-found` | Id does not exist |
| 415 | `unsupported-media-type` | `Content-Type` is not `application/json` |
| 503 | `store-unavailable` | Store failed or exceeded the 3-second command timeout; safe to retry |

Unknown request fields are rejected (`unexpected-field`); only `name` and
`priceTicks` are accepted. The full contract lives in
[`docs/design/2026-12-13-19-10-http-api.openapi.yaml`](docs/design/2026-12-13-19-10-http-api.openapi.yaml)
(OpenAPI 3.1.1, rev 0.1.0).

## UI pages

| Route | Page | Behaviour |
|---|---|---|
| `/catalog` | `Pages/Items/Index.cshtml` | Heading, health badge, item table or empty state, load-error region with retry; no search or pagination in rev 0.1.0 |
| `/catalog/new` | `Pages/Items/Create.cshtml` | Name and price form; error summary takes focus and links to fields; input is retained on error; Cancel returns to the list |

Accessibility: WCAG 2.2 AA contrast targets, keyboard-visible focus, inline
error text linked with `aria-describedby`, `aria-invalid`, single-use form
idempotency key against double submits, submit button disabled while saving.
Styling is inline in `Pages/Shared/_Layout.cshtml`; no external fonts, images
or scripts.

## Configuration

| Setting | Environment variable | Default | Notes |
|---|---|---|---|
| `Catalog:DbPath` | `CATALOG_DB_PATH` | `catalog.db` beside the app | SQLite file path; parent directory must exist; pending EF Core migrations are applied when the host starts |
| — | `ASPNETCORE_URLS` | launch profile (`http://localhost:5000`) | Listen address; Docker sets `http://+:8080` |
| `Logging:LogLevel:Default` | `Logging__LogLevel__Default` | `Information` | Serilog console output |
| — | `CATALOG_DB_PATH=/data/catalog.db` | — | Set inside the Docker image; mount `/data` |

Copy [`.env.example`](.env.example) to `.env` if you use a local env loader;
the app itself reads process environment variables and ASP.NET configuration,
not `.env` files.

## Docker

```bash
docker build -t dotnet-showcase .
docker run --rm -p 8080:8080 -v showcase-data:/data dotnet-showcase
curl -s http://localhost:8080/health
```

The build stage uses `mcr.microsoft.com/dotnet/sdk:11.0`; the runtime stage
uses `mcr.microsoft.com/dotnet/aspnet:11.0`, runs as non-root user `app`,
exposes 8080, and keeps `catalog.db` on the `/data` volume.

## Tests and gates

One command per tier:

```bash
dotnet test tests/unit
dotnet test tests/component
dotnet test tests/live
dotnet test tests/e2e
```

| Tier | Scope | Count | Negative coverage |
|---|---|---|---|
| unit | Domain, Application (no I/O) | 35 | invalid name/price, missing item, store failure, cancellation |
| component | Use cases with fake ports | 10 | rejected input, dependency failure, ordering |
| live | Real SQLite store, constraints and EF migrations | 15 | duplicate id, CHECK violations, corruption, lock contention, invalid migration file, rollback/re-apply |
| e2e | Real composition root over HTTP, Razor routes and migration startup | 77 | 400/404/415/503, malformed JSON, locked store, invalid database at startup, accessibility routes |

Whole gate (same commands as CI):

```bash
export PATH="$HOME/.dotnet:$PATH" DOTNET_NOLOGO=1
dotnet tool restore
dotnet format --verify-no-changes
dotnet build DotNetShowcase.sln -warnaserror
dotnet test DotNetShowcase.sln -warnaserror
dotnet test tests/e2e --settings tests/e2e/coverlet.runsettings --collect:"XPlat Code Coverage" --results-directory coverage/e2e
python3 scripts/check_coverage.py coverage/e2e
(cd tests/unit && dotnet stryker --config-file stryker-config.json --project Domain.csproj && dotnet stryker --config-file stryker-config.json --project Application.csproj)
dotnet list DotNetShowcase.sln package --vulnerable --include-transitive
bash scripts/check-granularity.sh
bash scripts/check_secrets.sh
bash scripts/check_architecture.sh
python3 scripts/check_readme.py
```

- **Coverage:** e2e must be 100 % line and branch over Application,
  Infrastructure and Web. `tests/e2e/coverlet.runsettings` sets that scope.
- **Mutation:** 100 % over Domain and Application with the unit and
  component suites together as killing tests.
  `tests/unit/stryker-config.json` lists both test projects. A surviving
  mutant fails the command; add a test that kills it. Inline
  `// Stryker disable once` comments exist only in Domain and Application
  with a proof of equivalence beside each (`grep -rn "Stryker disable" src`).
- **Granularity:** `check-granularity.sh` greps the scenario ids from the
  design documents and fails if any expected id is missing from its tier.
- **Secrets:** `check_secrets.sh` scans tracked text files for token
  patterns and absolute user paths. It must print `secrets check: ok`.
- **Audit:** `dotnet list package --vulnerable --include-transitive` reports
  no vulnerable packages.
- **Format and build:** `dotnet format --verify-no-changes` and
  `-warnaserror` keep the tree clean.
- **Architecture:** `check_architecture.sh` rejects EF Core, SQLite, ASP.NET,
  Infrastructure and Web imports in Domain and Application, and rejects ORM
  types in the port/core projects.
- **README/diagram:** `check_readme.py` checks required sections, relative
  links, embedded Draw.io SVG sources and the diagram box check.

Stryker and `dotnet-ef` need `dotnet tool restore` once per clone; the manifest
is `.config/dotnet-tools.json`.

## Extension recipe

### Swap the EF Core provider or database file

1. Keep the `ICatalogStore` port and domain types unchanged; they contain no
   EF Core types.
2. Change the provider options in `src/Web/Program.cs` (`UseSqlite` today)
   and the connection string source (`Catalog:DbPath` / `CATALOG_DB_PATH`).
3. Update `src/Infrastructure/CatalogDbContext.cs` only if provider-specific
   configuration is required; keep `CatalogItemRow` inside Infrastructure.
4. Regenerate migrations for the new provider into
   `src/Infrastructure/Migrations` with `dotnet ef migrations add` and verify
   `Database.Migrate()` applies from an empty database.
5. Run `tests/live` and `tests/e2e`; they own the real database and host
   startup checks.

### Add a use case, port, adapter or API route

1. Write the design and negative cases in `docs/design/` first.
2. Add the abstraction type and outbound port method in `src/Application` or
   `src/Domain`; never reference EF Core or ASP.NET from those projects.
3. Implement the use case returning an explicit result union; map store
   exceptions to `StoreFailed` so they become 503.
4. Implement the port in `src/Infrastructure`, map `CatalogItemRow` to the
   abstraction record, and add a migration if the schema changes.
5. Register the adapter in `src/Web/Program.cs` and add the endpoint or page in
   `src/Web`.
6. Add unit/component/live/e2e tests, including a negative case per tier, then
   run the whole gate.

## Use recommendations

Use this template for small, gated .NET HTTP/UI services that need a single
SQLite file, explicit hexagonal boundaries, migrations and strong quality
gates. Do not use it unchanged for multi-tenant identity, high-concurrency
write workloads, distributed transactions or multi-service deployments; add
those capabilities behind new ports and adapters instead.

- **Do** keep Domain and Application free of EF Core, SQLite and ASP.NET
  types; put every external dependency behind an outbound port.
- **Do** change the schema through a new migration in `src/Infrastructure/Migrations`
  and let startup apply pending migrations.
- **Do** keep credentials out of tracked files and use environment variables
  or a local `.env` loader.
- **Do not** call `EnsureCreated` as the production migration path, bypass the
  port from an endpoint, or lower coverage/mutation thresholds to make a change
  pass.
- **Do** run the whole gate locally before pushing; CI repeats it on every
  push and pull request.

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| `dotnet: command not found` | SDK is in `$HOME/.dotnet` | `export PATH="$HOME/.dotnet:$PATH"` |
| Port already in use | Another server holds the port | Set `ASPNETCORE_URLS=http://127.0.0.1:<free port>` |
| Changes to database file not visible | App runs with its own `catalog.db` path | Set `CATALOG_DB_PATH` to an absolute path you control |
| `503 store-unavailable` under concurrent writes | SQLite file lock exceeded the 3-second command timeout | Retry; the request is safe to repeat, and the form shows a retry message |
| Stryker exits non-zero with survivors | A mutant is not killed by unit+component tests | Add or strengthen a test; do not lower the threshold |
| Stryker or coverlet writes `StrykerOutput/` or `coverage/` | Local gate residue | Gitignored; delete when done |
| CI warning about Node.js 20 actions | `actions/checkout@v4` and `actions/setup-dotnet@v4` are forced onto Node.js 24 | Warning only; bump the action versions when newer majors are available |
| `secrets check` fails | A token pattern or absolute path appears in a tracked text file | Remove the path or secret; use placeholders such as `{scratch}` or relative paths |
| Startup fails with a SQLite database error | The configured `CATALOG_DB_PATH` is not a valid SQLite file or is unreadable | Point `CATALOG_DB_PATH` at a writable directory with a new `.db` path, or remove the corrupt run-owned file |
| `dotnet ef` is not recognized | Tools have not been restored or `$HOME/.dotnet/tools` is not on `PATH` | Run `dotnet tool restore` and `export PATH="$HOME/.dotnet/tools:$PATH"` |
| New migration is not applied | The migration was generated outside `src/Infrastructure/Migrations` or the host did not restart | Generate into `src/Infrastructure/Migrations` and restart the host so `Database.Migrate()` applies it |
| `architecture check: failed` | EF Core, SQLite, ASP.NET, Infrastructure or Web leaked into Domain/Application | Move the type to an adapter in `src/Infrastructure` or `src/Web` and keep ports on abstraction types |

## Documentation index

| Document | Content |
|---|---|
| [Product tree](docs/design/2026-12-13-19-10-product-tree.md) | Purpose, feature, use cases, context |
| [Architecture tree](docs/design/2026-12-13-19-10-architecture-tree.md) | Layer responsibilities and tier scope |
| [Data model](docs/design/2026-12-13-19-10-data-model.md) | CatalogItem fields, tick rule, constraints |
| [HTTP API contract](docs/design/2026-12-13-19-10-http-api.openapi.yaml) | OpenAPI 3.1.1, rev 0.1.0 |
| [E2E use cases](docs/design/2026-12-13-19-10-e2e-use-case.md) | UC-1 to UC-3 and sequence diagrams |
| [E2E negative cases](docs/design/2026-12-13-19-10-e2e-negative-cases.md) | Failure campaign E4–E9 |
| [API conformance cases](docs/design/2026-12-13-19-10-api-conformance-cases.md) | API1–API14 matrix |
| [Data integrity cases](docs/design/2026-12-13-19-10-data-integrity-cases.md) | INT1–INT7 constraints and recovery |
| [Unit test cases](docs/design/2026-12-13-19-10-unit-test-cases.md) | U1–U11 branch ledger |
| [Component test cases](docs/design/2026-12-13-19-10-component-test-cases.md) | C1–C9 interaction ledger |
| [Live test cases](docs/design/2026-12-13-19-10-live-test-cases.md) | L1–L7 round-trip notebook |
| [UI interaction cases](docs/design/2026-12-13-19-10-ui-interaction-cases.md) | UI1–UI10 transitions |
| [Accessibility cases](docs/design/2026-12-13-19-10-accessibility-cases.md) | A11Y1–A11Y6 transcripts |
| [Visual regression cases](docs/design/2026-12-13-19-10-visual-regression-cases.md) | Visual checks |
| [UI/UX design](docs/design/2026-12-13-19-10-ui-ux-design.md) | Journey, screens, states |
| [Design system](docs/design/2026-12-13-19-10-design-system.md) | Tokens, colours, type scale |
| [Screen spec](docs/design/2026-12-13-19-10-screen-spec.md) | Screen states and layouts |
| [Component spec](docs/design/2026-12-13-19-10-component-spec.md) | Reusable components |
| [Accessibility](docs/design/2026-12-13-19-10-accessibility.md) | WCAG 2.2 AA targets and evidence |
| [Diagrams](docs/design/) | draw.io sources with SVG exports beside them |
| [Showcase plan](docs/plans/2026-12-13-19-10-dotnet-showcase.md) | Original delivery plan and gates |
| [Template plan](docs/plans/2026-12-20-16-17-dotnet-template-publish.md) | Publication plan for this repository |

## License

Apache License 2.0. See [LICENSE](LICENSE).
