# Delivery plan: DotNetShowcase (.NET + NuGet showcase)

![2026-12-13-19-10-dotnet-showcase](../design/2026-12-13-19-10-dotnet-showcase.drawio.svg)

## Header

| Field | Value |
|---|---|
| Objective | Greenfield ASP.NET Core showcase (JSON API + Razor UI, EF Core SQLite) proving a complete NuGet workflow: Central Package Management, lockfiles, audit, four xUnit tiers at 100% coverage/mutation |
| Repository | `/Users/mavasbel/Dev/repos/dotnet-showcase` (new; created in Step 1) |
| Session record | `/Users/mavasbel/Dev/repos/docs/sessions/ses_d8de92e0fffeL7iNTV2VT4h13X.md` |
| Worktree | `/Users/mavasbel/Dev/repos/dotnet-showcase/worktrees/feat-showcase` (created in Step 1) |
| Base commit | TBD in Step 1 (initial-commit SHA recorded in session record before any feature work) |
| Plan file | `/Users/mavasbel/Dev/repos/dotnet-showcase/docs/plans/2026-12-13-19-10-dotnet-showcase.md` |
| Approval sidecar path | `/Users/mavasbel/Dev/repos/dotnet-showcase/docs/plans/2026-12-13-19-10-dotnet-showcase.md.sha256`; never put the digest value in this plan |
| Authorization source | User approval via Plannotator gate on this plan file (pending; Completion) |
| Scratch | `/private/var/folders/_m/jyv5nmsn4y305mjjcm_4fq240000gn/T/opencode/ses_d8de92e0fffeL7iNTV2VT4h13X/2026-12-13-19-10-dotnet-showcase` |

## Scope and exclusions

Deliver: `DotNetShowcase.sln` (TFM `net10.0`, SDK 11.0.101) with projects Domain, Application, Infrastructure, Web, tests/unit, tests/component, tests/live, tests/e2e; Central Package Management + per-project `packages.lock.json`; Minimal API (`GET/POST /items`, `GET /items/{id}`, `GET /health`) served with a two-screen Razor UI (Catalog list, New item form, dark OLED theme); EF Core SQLite (`catalog.db` gitignored); Serilog; FluentValidation; OpenAPI; Dockerfile; README run commands.
Preserve: workspace repos untouched; no cloud, paid service, secret, or host change beyond the user-approved brew install in Step 2.
Non-goals: authentication, pagination (contract rev 0.1.0 is unpaginated), Blazor/React frontends, cloud deploy.
Credentials boundary: none (no secrets; synthetic seed only). Irreversible actions: none after approval except `git init`/brew install, both user-visible and recorded.

## Architecture and scenarios

- Product tree: `docs/design/2026-12-13-19-10-product-tree.md` (UC-1 list, UC-2 create, UC-3 get-by-id; context + product-tree + 3 sequence diagrams embedded).
- Architecture tree: `docs/design/2026-12-13-19-10-architecture-tree.md` (hexagonal: Domain core; Application ports + use cases; Infrastructure EF Core/Serilog outbound adapters; Web inbound adapter + sole composition root; node names used unchanged in code).
- Data model: `docs/design/2026-12-13-19-10-data-model.md` (CatalogItem: Id INTEGER PK, Name TEXT NOT NULL, PriceTicks INTEGER NOT NULL, CreatedAt TEXT NOT NULL; integer-tick price rule).
- HTTP contract: `docs/design/2026-12-13-19-10-http-api.openapi.yaml` (rev 0.1.0).
- Experience: `2026-12-13-19-10-ui-ux-design.md`, `2026-12-13-19-10-design-system.md` (Dark OLED provenance: query `dotnet admin crud developer tool`, script `~/.opencode/skills/ui-ux-pro-max/scripts/search.py`), `2026-12-13-19-10-screen-spec.md`, `2026-12-13-19-10-component-spec.md`, `2026-12-13-19-10-accessibility.md`.
- Scenarios: `2026-12-13-19-10-e2e-use-case.md`, `2026-12-13-19-10-e2e-negative-cases.md`, `2026-12-13-19-10-unit-test-cases.md`, `2026-12-13-19-10-component-test-cases.md`, `2026-12-13-19-10-live-test-cases.md`, `2026-12-13-19-10-api-conformance-cases.md`, `2026-12-13-19-10-data-integrity-cases.md`, `2026-12-13-19-10-ui-interaction-cases.md`, `2026-12-13-19-10-accessibility-cases.md`, `2026-12-13-19-10-visual-regression-cases.md`.

## Selected artifacts and requirements

| Trigger evidence | Template source (absolute) | Completed artifact (absolute) | Requirement/scenario authority | Applicable control |
|---|---|---|---|---|
| New user capability (UC-1..3) | `/Users/mavasbel/.config/opencode/templates/designs/documents/foundation/product-tree.md` | `/Users/mavasbel/Dev/repos/dotnet-showcase/docs/design/2026-12-13-19-10-product-tree.md` | E2E use case + sequence per UC | feature-delivery |
| External HTTP API (`/items`, `/health`) | `/Users/mavasbel/.config/opencode/templates/designs/documents/api/http-api.openapi.yaml` | `/Users/mavasbel/Dev/repos/dotnet-showcase/docs/design/2026-12-13-19-10-http-api.openapi.yaml` | api-conformance-cases | api-change |
| Data persistence (SQLite CatalogItem) | `/Users/mavasbel/.config/opencode/templates/designs/documents/foundation/data-model.md` | `/Users/mavasbel/Dev/repos/dotnet-showcase/docs/design/2026-12-13-19-10-data-model.md` | data-integrity-cases | test-and-quality-gates |
| Security boundary (public web input) | `/Users/mavasbel/.config/opencode/templates/designs/documents/governance/security.md` | none: covered by validation + abuse rows in `2026-12-13-19-10-api-conformance-cases.md` and `2026-12-13-19-10-e2e-negative-cases.md`; no auth/session/store of secrets | conformance + negative cases | security-remediation as plan gate (audit), not a doc |
| Personal data | `/Users/mavasbel/.config/opencode/templates/designs/documents/governance/privacy.md` | none: synthetic seed only, no identity; evidence: data-model seed section | none | none |
| UI interaction (2 Razor screens) | `/Users/mavasbel/.config/opencode/templates/designs/documents/experience/ui-ux-design.md` + `design-system.md` + `screen-spec.md` + `component-spec.md` + `accessibility.md` | `/Users/mavasbel/Dev/repos/dotnet-showcase/docs/design/2026-12-13-19-10-ui-ux-design.md` (+4 companions, same prefix) | ui-interaction / accessibility / visual-regression cases | ui-ux-delivery |
| GraphQL/event/migration/retirement/hypothesis | selection-matrix rows | none: no GraphQL, no events, no existing data, no retirement, no hypothesis; single-commit greenfield | none | none |
| Plan + controls | `/Users/mavasbel/.config/opencode/templates/plans/delivery-plan.md` | this file | steps below | baseline, worktree, review-rounds, test-and-quality-gates, e2e-gate, mutation-gate, integration, residue, session-close, rollout-and-rollback |

Selection gate: every row above has its source present and destination present-or-`none` with reason; unmapped changes = 0.
Destination audit: every completed destination embeds its diagrams once and ends with a Diagrams table; missing evidence/scenarios/gates = 0.

## Step contracts

| Step | Outcome | Dependencies | Executor | Progress number |
|---|---|---|---|---|
| 1 Init repo + baseline + worktree | git repo with initial commit; base SHA recorded; worktree ready; baseline gate log stored | none | main session | 0/8 |
| 2 SDK provision verified | `dotnet --info` shows SDK 11.0.101; sdks/runtimes listed | 1 | user installs, main verifies | 1/8 |
| 3 Scaffold + CPM + locks | sln + 8 projects build; `Directory.Packages.props` pins exact versions; lockfiles committed; granularity script exists | 2 | builder | 2/8 |
| 4 Domain + Application + unit | entities, ports, use cases; unit tier green with negatives | 3 | builder | 3/8 |
| 5 Infrastructure + component/live | EF Core SQLite + Serilog adapters; component/live tiers green | 4 | builder | 5/8 |
| 6 Web API + Razor UI + e2e | contract-conformant API + 2 screens; e2e tier green | 5 | builder | 6/8 |
| 7 Whole gate | formatter, build, 4 tiers, 100% unit+e2e coverage, 100% unit+e2e mutation, audit, diagrams, granularity green | 6 | builder, main verifies | 7/8 |
| 8 Integrate + residue + close | merge/PR per user choice; residue proven absent; session closed | 7 | main session | 8/8 |

### Step 1: Init repo + baseline + worktree

| Contract field | Completed value |
|---|---|
| Outcome | `/Users/mavasbel/Dev/repos/dotnet-showcase` is a git repo; initial commit (docs-only) SHA recorded as Base commit in session record; worktree `/Users/mavasbel/Dev/repos/dotnet-showcase/worktrees/feat-showcase` on branch `feat-showcase` exists |
| Inputs | Plan file (this file); session record; empty target dir (verified absent 2026-12-13) |
| Writable scope | `/Users/mavasbel/Dev/repos/dotnet-showcase` (init only), session record Base-commit field, `{scratch}/baseline/` |
| Untouched scope | All other workspace repos; SDK/host state; no NuGet changes |
| Commands | `git init /Users/mavasbel/Dev/repos/dotnet-showcase`; `git -C {repo} add docs`; `git -C {repo} commit -m "docs: showcase design baseline"`; record `git -C {repo} rev-parse HEAD`; `git -C {repo} worktree add worktrees/feat-showcase -b feat-showcase`; baseline log: `find docs -type f | LC_ALL=C sort > {scratch}/baseline/files.txt` |
| Expected binary gates | `git -C {repo} status --porcelain=v1` → exit 0 empty; `git -C {repo} worktree list` → includes `feat-showcase`; baseline file list stored |
| Recovery | Failure: `git -C {repo} status` diagnosis; remove half-created dir only if `rev-parse` fails (no commits yet) via `rm -rf {repo}` + `test ! -e {repo}`; owner: main |
| Retained items | git repo + docs tree (deliverable foundation); `{scratch}/baseline/files.txt` (baseline evidence) |
| Progress number | 0/8 → 1/8 |

### Step 2: SDK provision verified

| Contract field | Completed value |
|---|---|
| Outcome | SDK 11.0.101 present; `dotnet --list-sdks` and `--list-runtimes` outputs stored; TFM decision (`net10.0` if targeting pack present, else newest installed LTS/STS the SDK lists) recorded |
| Inputs | Step 1 done; brew `dotnet-sdk` 11.0.101 formulae (evidence 2026-12-13) |
| Writable scope | Host SDK (user-operated only); `{scratch}/sdk/` logs |
| Untouched scope | Repo contents; no code changes |
| Commands | User runs: `brew install --cask dotnet-sdk`; main verifies: `dotnet --info`, `dotnet --list-sdks`, `dotnet --list-runtimes` (each > `{scratch}/sdk/*.log`, exit 0) |
| Expected binary gates | `dotnet --info` → exit 0 and shows `11.0.101`; runtime list contains the chosen TFM's runtime |
| Recovery | Install failure: user re-runs with pasted log; agent diagnoses from transcript and hands one ready-to-run absolute-path command; no repo state to roll back |
| Retained items | `{scratch}/sdk/*.log` (provision evidence; deleted at residue unless plan retains) |
| Progress number | 1/8 → 2/8 |

### Step 3: Scaffold + CPM + locks

| Contract field | Completed value |
|---|---|
| Outcome | `DotNetShowcase.sln` + Domain, Application, Infrastructure, Web, tests/unit, tests/component, tests/live, tests/e2e (TFM from Step 2); `Directory.Build.props` + `Directory.Packages.props` (exact pins, newest mutually compatible set resolved by `dotnet restore`); per-project `packages.lock.json` committed; `scripts/check-granularity.sh` maps scenario ids (U/C/L/E + API + integrity + interaction + a11y) to suites |
| Inputs | Steps 1–2; architecture-tree node names; OpenAPI field names |
| Writable scope | `{worktree}/src`, `{worktree}/tests`, `{worktree}/Directory.*`, `{worktree}/scripts`, `{worktree}/*.sln`, `{worktree}/*.props`, lockfiles |
| Untouched scope | `docs/` (frozen after approval); host SDK; sibling repos |
| Commands | `dotnet new sln -n DotNetShowcase`; per project `dotnet new <classlib|web|razor|xunit>`; `dotnet sln add`; enable `<RestorePackagesWithLockFile>true`; `dotnet restore` (generates locks); `dotnet list package` recorded; own scratch subdir `{scratch}/scaffold/` for logs; `TMPDIR` + `DOTNET_CLI_HOME={scratch}/dotnet-home` + `NUGET_PACKAGES={scratch}/nuget` |
| Expected binary gates | `dotnet build {sln} -warnaserror` → exit 0; `git status --porcelain` in worktree shows only intended paths; every `packages.lock.json` exists (`find -name packages.lock.json | wc -l` = project count) |
| Recovery | Restore conflict: delete `{scratch}/nuget` cache, re-resolve pins to newest mutually compatible set, re-run; record pin changes in session record; owner: builder, main verifies |
| Retained items | sln + projects + CPM + locks + granularity script (deliverables) |
| Progress number | 2/8 → 3/8 |

### Step 4: Domain + Application + unit

| Contract field | Completed value |
|---|---|
| Outcome | CatalogItem entity (integer ticks), port interfaces, UC-1..3 handlers with validation; `tests/unit` green incl. negatives U1–U11 |
| Inputs | Step 3; product-tree UC ids; unit-test-cases ledger |
| Writable scope | `{worktree}/src/Domain`, `{worktree}/src/Application`, `{worktree}/tests/unit` |
| Untouched scope | Infrastructure, Web, other tiers, docs |
| Commands | implement; `dotnet test {worktree}/tests/unit -warnaserror --collect:"XPlat Code Coverage"`; coverage report asserts 100% line+branch over Domain+Application |
| Expected binary gates | unit tests exit 0; coverage 100% lines + 100% branches; granularity script reports unit ids U1–U11 present, missing = 0 |
| Recovery | Red: fix code (never lower gates); coverage gap: add killing test per branch; owner builder |
| Retained items | src/Domain, src/Application, tests/unit (deliverables) |
| Progress number | 3/8 → 4/8 |

### Step 5: Infrastructure + component/live

| Contract field | Completed value |
|---|---|
| Outcome | EF Core SQLite `EfCatalogStore`, Serilog wiring; component tier (fake-port interactions C1–C9) and live tier (real SQLite round-trips incl. constraint/deadline/cancellation) green |
| Inputs | Step 4; component/live/integrity ledgers |
| Writable scope | `{worktree}/src/Infrastructure`, `{worktree}/tests/component`, `{worktree}/tests/live` |
| Untouched scope | Domain, Application, Web, e2e, docs |
| Commands | implement; `dotnet test` per tier with coverage; live uses `catalog.test.db` under `{scratch}` (never repo `catalog.db`) |
| Expected binary gates | both tiers exit 0; live tier touches only `{scratch}` db (`git status` shows no `*.db`); integrity schedules pass |
| Recovery | SQLite lock/timeout: isolated test db per case, retry ≤3 while pass count rises, else report blocker; owner builder |
| Retained items | src/Infrastructure, tests/component, tests/live (deliverables) |
| Progress number | 4/8 → 5/8 |

### Step 6: Web API + Razor UI + e2e

| Contract field | Completed value |
|---|---|
| Outcome | Minimal API routes + Razor screens conforming to OpenAPI rev 0.1.0 and screen/component specs; `tests/e2e` (WebApplicationFactory + UI route asserts) green incl. 400/404 negatives |
| Inputs | Steps 4–5; http-api contract; e2e + conformance + interaction + a11y + visual ledgers |
| Writable scope | `{worktree}/src/Web`, `{worktree}/tests/e2e`, `{worktree}/Dockerfile`, `{worktree}/README.md`, `{worktree}/.env.example` |
| Untouched scope | Domain/Application/Infrastructure public surfaces (extend only via ports); docs |
| Commands | implement; `dotnet run --project src/Web` smoke: `curl /health` → 200, `curl /items` → `[]`; `dotnet test tests/e2e`; OpenAPI diff vs contract (no breaking change) |
| Expected binary gates | smoke exit 0 with exact bodies; e2e exit 0; conformance rows 12/12 pass; no secret in repo (`grep -ri secret|token|key .env* src | grep -v example` → exit 1) |
| Recovery | Contract deviation returns to planner (plan change, new approval); UI a11y failure fixed in markup, never by lowering thresholds |
| Retained items | src/Web, tests/e2e, Dockerfile, README, .env.example (deliverables) |
| Progress number | 5/8 → 6/8 |

### Step 7: Whole gate

| Contract field | Completed value |
|---|---|
| Outcome | All gates below green on the worktree; results logged to `{scratch}/gate/`; builder hands returns, main re-runs affected gates against baseline |
| Inputs | Steps 1–6 |
| Writable scope | `{scratch}/gate/` logs only (no source changes except gate-forced fixes, each recorded) |
| Untouched scope | Design docs; git main; host |
| Commands | order: `dotnet format --verify-no-changes`; `dotnet build -warnaserror`; unit/component/live/e2e tests; coverage (unit 100/100, e2e 100/100); `dotnet-stryker` unit then e2e (score 100 each); `dotnet list package --vulnerable --include-transitive` (0 vulnerabilities); `scripts/check-granularity.sh` (missing 0); diagram gates per 8.4 on every Diagrams-table file |
| Expected binary gates | each command exit 0 with stated threshold; Stryker score = (killed+timeout)/(killed+timeout+survived+no coverage) = 100; audit 0; granularity missing 0 |
| Recovery | Any red blocks: fix forward ≤2 attempts while the number improves (coverage/mutation deltas recorded), else stop and report blocker with logs; owner builder, verifier main |
| Retained items | `{scratch}/gate/` logs (evidence; trimmed at residue to summary) |
| Progress number | 6/8 → 7/8 |

### Step 8: Integrate + residue + close

| Contract field | Completed value |
|---|---|
| Outcome | User-chosen merge or PR executed by main only; residue scan clean; session record closed with final status |
| Inputs | Step 7 green; user merge/PR choice (asked, never assumed) |
| Writable scope | git refs (main session only); session record; deletion of scratch paths by absolute path |
| Untouched scope | Everything outside Retained table after cleanup |
| Commands | `git -C {worktree} status --porcelain` review; main merges (ff-only; on `main` checked out prefer reviewer's append-only revert per memory #11044; never `reset --hard`, `commit --amend`, `push --force`); `branch -d` only after HEAD==main==tip and last subject check; residue: `find {roots} -newer {marker} | LC_ALL=C sort > after.txt; comm -13 before.txt after.txt` scan; delete each residue path, prove `test ! -e {path}` → 0 |
| Expected binary gates | merge exit 0; `git status --porcelain` clean; every deleted residue path `test ! -e` → 0 |
| Recovery | Wrong-merge signature (`merge --ff-only` exit 0 + `status --porcelain` line, memory #11085): stop, escalate to third layer, never `reset`/`update-ref` |
| Retained items | merged deliverables + Retained table only |
| Progress number | 7/8 → 8/8 |

## Delegation map

Each brief carries its step row + full contract above, absolute paths, own `{scratch}/{step}/` subdir, gap reporting, every created/changed/deleted path in the return. No commit, push, or release by subagents. Main verifies returns (re-runs gates or inspects diff) before recording green. Never delegated: user questions, approval, destructive/irreversible ops, secrets, baseline (Step 1), stage/final gates (Step 7 re-run, Step 8). At most two levels, only when the brief permits.

## Execution and cache isolation

Approval (`shasum -c` OK, Plannotator approved) → Step 1 (init + baseline + worktree) → Steps 2–6 feature work in worktree only → e2e last (Step 6) → Step 7 final gate → Step 8 integration choice → cleanup → close. Scratch resolved before any `TMPDIR` change: `TMPDIR={scratch}`, `DOTNET_CLI_HOME={scratch}/dotnet-home`, `NUGET_PACKAGES={scratch}/nuget`, coverage under `{scratch}`. Values recorded in session record; restoration proven by `printenv` + `test -d` before/after. Retry cap: 2 per gate while its number improves; stop on flat result, report blocker.

## Whole gate

| Check | Command and working directory | Expected binary result | Evidence path | Applicability reason |
|---|---|---|---|---|
| Format | `dotnet format --verify-no-changes` in worktree | exit 0 | `{scratch}/gate/format.log` | code scope |
| Build | `dotnet build DotNetShowcase.sln -warnaserror` in worktree | exit 0 | `{scratch}/gate/build.log` | code scope |
| Unit tier + negatives | `dotnet test tests/unit` in worktree | exit 0 | `{scratch}/gate/unit.log` | U1–U11 + negatives |
| Component tier | `dotnet test tests/component` in worktree | exit 0 | `{scratch}/gate/component.log` | C1–C9 |
| Live tier | `dotnet test tests/live` in worktree | exit 0, no repo `*.db` | `{scratch}/gate/live.log` | SQLite round-trips |
| E2E tier + negatives | `dotnet test tests/e2e` in worktree | exit 0 | `{scratch}/gate/e2e.log` | UC-1..3 + 400/404 |
| Granularity | `scripts/check-granularity.sh` in worktree | exit 0, missing 0 | `{scratch}/gate/granularity.log` | scenario-tag law |
| Unit coverage 100/100 | coverlet report over Domain+Application | 100% line, 100% branch | `{scratch}/gate/cov-unit/` | AGENTS 6.3 |
| E2E coverage 100/100 | coverlet report over full scope | 100% line, 100% branch | `{scratch}/gate/cov-e2e/` | AGENTS 6.3 |
| Unit mutation 100 | `dotnet-stryker` on unit scope | score 100 | `{scratch}/gate/mut-unit/` | AGENTS 6.3 |
| E2E mutation 100 | `dotnet-stryker` on e2e scope | score 100 | `{scratch}/gate/mut-e2e/` | AGENTS 6.3 |
| Vulnerable packages | `dotnet list package --vulnerable --include-transitive` in worktree | exit 0, 0 vulnerabilities | `{scratch}/gate/audit.log` | NuGet showcase core |
| Diagrams | 8.4 gate per Diagrams-table file in `docs/design/` | fresh + content 1 + links 0 + box ok | `{scratch}/gate/diagrams.log` | every design doc + plan |
| Config restoration | `printenv TMPDIR DOTNET_CLI_HOME NUGET_PACKAGES`; `test` homes | values under scratch, restored after | `{scratch}/gate/env.log` | isolation law |
| Residue scan | marker + `find … \| LC_ALL=C sort` + `comm -13/-23` | only Retained remain | `{scratch}/gate/residue.log` | residue law |
| Baseline stability | re-run affected gates per step vs `{scratch}/baseline/` | no new failure | per-step logs | zero-regression law |

## Failure and rollback

Each step's Recovery field names its failure, safe state, owner, authorized reversal, and verification. Last reversible point: Step 7 green worktree (Step 8 merge is the point of no return; authorized only by the user's merge/PR choice). Data compatibility: single-entity SQLite, destructive recreate allowed pre-merge (`rm catalog*.db` by absolute path). Post-recovery: re-run Whole gate rows the step touched. Any change to requirements, scenarios, gates, or approved plan text returns to the planner for review, new approval, and a new sidecar; never continue under a stale digest.

## Retained

| Absolute path | Reason |
|---|---|
| `/Users/mavasbel/Dev/repos/dotnet-showcase/src/**` | deliverable: hexagonal implementation |
| `/Users/mavasbel/Dev/repos/dotnet-showcase/tests/**` | deliverable: four tiers |
| `/Users/mavasbel/Dev/repos/dotnet-showcase/docs/**` | deliverable: design + plan + diagrams |
| `/Users/mavasbel/Dev/repos/dotnet-showcase/Dockerfile`, `README.md`, `.env.example`, `Directory.*`, `packages.lock.json` | deliverable: reproducible build |
| `{scratch}/gate/` summary + `{scratch}/baseline/files.txt` | verification evidence |

## Completion

Review rounds: at most 3 per artifact; repeat only while high/medium findings fall; stop at first clean pass or flat count. Clean pass = 0 high/medium + runnable gates green + approved Plannotator decision. Digest: `shasum -a 256 {plan} > {plan}.sha256`; verify `shasum -a 256 -c {plan}.sha256` → exit 0 `{plan}: OK`. Then record final gate evidence, merge/PR choice, residue closure, final session status.

## Diagrams

| File (absolute source and SVG paths) | Kind | Title | Parent | Embed |
|---|---|---|---|---|
| `/Users/mavasbel/Dev/repos/dotnet-showcase/docs/design/2026-12-13-19-10-dotnet-showcase.drawio` and `.drawio.svg` | plan | Plan: DotNetShowcase | none | top |
| host: `/Users/mavasbel/Dev/repos/dotnet-showcase/docs/design/2026-12-13-19-10-product-tree.md` | product tree | Product tree: DotNetShowcase | none | host |
| host: `/Users/mavasbel/Dev/repos/dotnet-showcase/docs/design/2026-12-13-19-10-architecture-tree.md` | architecture | Architecture: DotNetShowcase | none | host |
| host: `/Users/mavasbel/Dev/repos/dotnet-showcase/docs/design/2026-12-13-19-10-data-model.md` | data model | Data model: Catalog | none | host |
| host: `/Users/mavasbel/Dev/repos/dotnet-showcase/docs/design/2026-12-13-19-10-ui-ux-design.md` | flowchart/state | Flowchart: Catalog tasks; State: Catalog screens | none | host |
