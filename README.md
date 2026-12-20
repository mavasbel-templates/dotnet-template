# DotNetShowcase — Catalog

Anonymous local catalog of items with integer-tick prices. Minimal JSON
API plus two server-rendered Razor pages, backed by EF Core on SQLite.

## Quickstart

```bash
export PATH="$HOME/.dotnet:$PATH" DOTNET_NOLOGO=1
dotnet restore DotNetShowcase.sln
dotnet build DotNetShowcase.sln -warnaserror
dotnet run --project src/Web
```

Smoke (fresh shell, app database kept outside the repo):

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

## Layout

- `src/Web/Program.cs` — sole composition root: Serilog console
  logging, `EfCatalogStore` on the configured database file, the
  Application use cases, the Minimal API, and the Razor Pages.
- `src/Web/CatalogEndpoints.cs` — `GET /health`, `GET /items`,
  `POST /items`, `GET /items/{id}` per `docs/design/...-http-api.openapi.yaml`
  rev 0.1.0. Errors are always `{"code","message"}`: bad input gives 400,
  an unknown id gives 404, a store failure gives 503.
- `src/Web/Pages/Items/Index.cshtml(.cs)` — route `/catalog`: heading,
  service health badge, item table or empty state, load-error region with
  retry. `Create.cshtml(.cs)` — route `/catalog/new`: name and price
  form with an inline error summary that takes focus, retained input, and
  a Cancel link. No search: rev 0.1.0 defines the list as unpaginated
  with no query parameters.
- `src/Web/Pages/Shared/_Layout.cshtml` — inline dark-OLED styling only
  (slate `#1E293B`/`#0F172A`, accent `#22C55E`, text `#F8FAFC`/`#94A3B8`;
  system and JetBrains Mono stacks). No external references, inline SVG
  icons only.
- `tests/e2e/` — xUnit over `WebApplicationFactory` with one run-owned
  SQLite file per test under `$TMPDIR/step6`: journey tags E1–E9, wire
  tags API1–API14, route tags UI1–UI10 and A11Y1–A11Y6.
- `Dockerfile` — SDK build, runtime image, `/data` volume for
  `catalog.db`, non-root `app` user.

## Behavior notes

- Database file: beside the app (`catalog.db`) by default; override with
  the `Catalog:DbPath` setting or the `CATALOG_DB_PATH` environment
  variable (Docker sets it to `/data/catalog.db`).
- Store failures answer 503 with code `store-unavailable` and a retry
  affordance, never internal detail. A contended store is bounded by a
  3-second command timeout, so a wedged store fails instead of hanging.
- Connection pooling is off, so every store open is a fresh file open.
- The Razor form guards double submits three ways: the submit control is
  disabled on submit with pending text, each form carries a single-use
  idempotency key the server consumes on success (Post/Redirect/Get),
  and a repeated post redirects to the list without creating again.
  API posts carry no key and are not idempotent, per the contract.
- Razor page files live under `Pages/Items/` (`/Items/Index`,
  `/Items/Create`) and are routed to `/catalog` and `/catalog/new`.

## Gates

```bash
dotnet format --verify-no-changes
dotnet build DotNetShowcase.sln -warnaserror
dotnet test DotNetShowcase.sln -warnaserror
dotnet test tests/e2e --settings tests/e2e/coverlet.runsettings --collect:"XPlat Code Coverage" --results-directory coverage/e2e
python3 scripts/check_coverage.py coverage/e2e
(cd tests/unit && dotnet stryker --config-file stryker-config.json --project Domain.csproj && dotnet stryker --config-file stryker-config.json --project Application.csproj)
dotnet list DotNetShowcase.sln package --vulnerable --include-transitive
bash scripts/check-granularity.sh
bash scripts/check_secrets.sh
```

E2e coverage must be 100 % line and branch over Application,
Infrastructure and Web (`tests/e2e/coverlet.runsettings` sets the scope).
Mutation is gated at 100 % with the unit and component suites together as
the killing tests over Domain and Application (`tests/unit/stryker-config.json`
lists both test projects). Inline `// Stryker disable once` comments in
`src/` are limited to Domain and Application mutants proven equivalent;
`grep -rn "Stryker disable" src` lists them.

`check-granularity.sh` passes with missing count 0: E1–E9 and API1–API14
are asserted in `tests/e2e`, and UI1–UI10 plus A11Y1–A11Y6 are asserted
at route level in `tests/e2e/CatalogRouteCoverageTests.cs`. The
pagination case stays N/A per contract rev 0.1.0.

`check_secrets.sh` scans tracked text files for secret patterns and
absolute user paths; it must print `secrets check: ok`.
