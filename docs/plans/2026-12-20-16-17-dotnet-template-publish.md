# Plan: publish dotnet-showcase as mavasbel-templates/dotnet-template

Date: 2026-12-20. Session: ses_d8de92e0fffeL7iNTV2VT4h13X (parked request in `/Users/mavasbel/Dev/repos/docs/sessions/ses_d8de92e0fffeL7iNTV2VT4h13X.md`).

## Objective

Turn the finished showcase in `/Users/mavasbel/Dev/repos/dotnet-showcase` (main at `6623563`) into a private, gated GitHub template repository at `https://github.com/mavasbel-templates/dotnet-template`, matching the settings and required files of its siblings `python-template`, `typescript-template` and `mcp-server-template`, and push it after the user approves this plan.

Decisions taken with the user (2026-12-20):

- The catalog stays as the template's sample code and design documents.
- Repository name `mavasbel-templates/dotnet-template`; the solution and projects keep the `DotNetShowcase` name as the sample app name.

Out of scope: any change to the catalog's behaviour; public visibility; wiki, issues or description/topics (siblings have none); post-push changes.

## Evidence read (2026-12-20)

- `gh repo view mavasbel-templates/dotnet-template` → repository does not exist.
- `gh repo list mavasbel-templates` → 8 repos, siblings present as listed above.
- `gh api repos/mavasbel-templates/python-template/git/trees/HEAD?recursive=1` → has `.github/workflows/ci.yml`, `LICENSE`, `scripts/check_secrets.sh`, `.env.example`, README, lockfile; no `.template.config` in python or typescript templates; `gh repo view --json isTemplate` was recorded as true for the siblings in the previous session record.
- `python-template/contents/.github/workflows/ci.yml` → triggers on push and pull_request, runs locked sync, lint, format check, type check, unit with coverage, e2e with coverage, component and live tiers, mutation, arch check, secrets check.
- `python-template/contents/scripts/check_secrets.sh` → bash, `set -euo pipefail`, BSD+GNU compatible grep, scans an explicit file list excluding `.git`, `.venv`, `dist`, `node_modules`, and itself; two patterns: secret tokens and absolute paths (`/Users/...`, `/private/`, `/home/...`).
- `python-template/contents/LICENSE` → Apache License 2.0. Commit messages end with `Assisted-by: Claude Opus 5.5`.
- Showcase tree: no `LICENSE`, no `.github/`, no `scripts/check_secrets.sh`, no remote (`git remote -v` empty). `scripts/` has only `check-granularity.sh`.

## Problems and handling

| Problem | Cause | Handling |
|---|---|---|
| Repo does not exist | Never created | Step 5 creates it in the org, private, only after digest OK and user approval |
| Tokens lack delete scope | `gh auth status`: `repo`, `workflow` only | No rollback delete; the user grants `delete_repo` only if rollback is needed |
| CI runs two Stryker passes on a private repo | Paid Actions minutes | Accepted by the user earlier; CI mirrors the local whole gate, one workflow |
| Current AGENTS mutation rule differs from the showcase config | AGENTS section 6.3 now gates mutation with unit+component together and states e2e has no mutation gate | Step 2 aligns the template: one mutation config covering Domain+Application with unit+component tests; the e2e-tier Stryker config and its inline ignores are removed or adapted only as required to keep this rule; e2e coverage stays 100 % line+branch |
| GitHub template flag | GitHub repo setting, not a file | Step 5 `gh repo edit --template --enable-wiki=false`; verified by `gh repo view --json isTemplate,hasWikiEnabled` |
| Absolute paths in tracked files | Earlier README had a scratch path (fixed) | New `scripts/check_secrets.sh` scans all tracked text files for paths and secrets; must exit 0 before push |

## Steps

| # | Step | Depends | Owner | Done when |
|---|---|---|---|---|
| 1 | Baseline + worktree | none | main session | digest OK; worktree `{repo}/worktrees/chore-dotnet-template` created; baseline whole gate on `main` green |
| 2 | Align gates with current AGENTS | 1 | builder | mutation single config (unit+component), e2e coverage 100 %, all gates green, README updated |
| 3 | Add missing template files | 2 | builder | `LICENSE`, `scripts/check_secrets.sh`, `.github/workflows/ci.yml`, `.template.config/template.json` added; local gates green |
| 4 | Whole gate + review | 3 | builder, main verifies | every Whole gate row green; plan changed only if needed |
| 5 | Repo create, push, settings | 4, approval | main session only | repo private, flag template, wiki off, `main` pushed, `ls-remote` equals local SHA, first CI run green |
| 6 | Residue + close | 5 | main session | residue scan clean; session record closed |

### Step 1: Baseline + worktree

- Inputs: `/Users/mavasbel/Dev/repos/dotnet-showcase` at `6623563`, clean tree.
- Commands: `shasum -a 256 -c /Users/mavasbel/Dev/repos/dotnet-showcase/docs/plans/...` is for the old plan; new plan digest becomes `{plan}.sha256`. `git worktree add /Users/mavasbel/Dev/repos/dotnet-showcase/worktrees/chore-dotnet-template -b chore-dotnet-template main`.
- Gates: digest `OK`; `git worktree list` shows the new worktree; baseline whole gate rows run in the worktree, all exit 0 (current numbers: unit 35, component 10, live 11, e2e 75, coverage 100/100 e2e, mutation 100 %).
- Retained: `{scratch}/baseline/` file list and logs.

### Step 2: Align gates with current AGENTS

- Inputs: `tests/unit/stryker-config.json`, `tests/e2e/stryker-config.json`, `tests/unit/unit.csproj`, `tests/component/component.csproj`, `README.md`.
- Work: one Stryker config mutating `src/Domain` and `src/Application` with killing tests from unit and component suites together; remove the e2e Stryker config and its inline-ignore comments that exist only for the e2e mutation gate; keep e2e coverage at 100 % line and branch over Application, Infrastructure, Web; README Gates section lists one command per gate.
- Gates: combined unit+component test command green; mutation score 100 % on the single config; e2e coverage 100/100; `dotnet format --verify-no-changes` exit 0; build `-warnaserror` exit 0.
- Retained: updated configs and README (deliverables).

### Step 3: Add missing template files

- Inputs: sibling files read from GitHub (see Evidence), showcase `.gitignore`, `Dockerfile`, `README.md`.
- Work:
  - `LICENSE`: Apache-2.0 text, same as `python-template/LICENSE`.
  - `scripts/check_secrets.sh`: bash, same two patterns and explicit-file-list approach as `python-template`, extended to the repo's file types (`*.cs`, `*.cshtml`, `*.csproj`, `*.props`, `*.sln`, `*.json`, `*.lock.json`, `*.md`, `*.yml`, `*.sh`, `*.example`, `Dockerfile`), pruning `bin`, `obj`, `.git`, `worktrees`, `StrykerOutput`, `TestResults`.
  - `.github/workflows/ci.yml`: on push and pull_request; ubuntu latest stable; setup-dotnet with 11.0.x; `dotnet restore --locked-mode`; `dotnet format --verify-no-changes`; build `-warnaserror`; unit, component, live, e2e tiers; e2e coverage 100/100 check; mutation 100 % check; vulnerability audit; granularity script; secrets script.
  - `.template.config/template.json`: name "DotNet Showcase Template", shortName `dotnet-showcase`, sourceName `DotNetShowcase`, tags C#, ASP.NET Core, Web, API, SQLite; so `dotnet new dotnet-showcase` instantiates the repo contents.
- Gates: `bash scripts/check_secrets.sh` prints `secrets check: ok` exit 0; `dotnet new list` shows the template only when packed/installed locally (optional check in scratch); whole gate unchanged and green.
- Retained: the four new files (deliverables).

### Step 4: Whole gate + review

- Rows: format, build `-warnaserror`, unit, component, live, e2e, e2e coverage 100/100, mutation 100 %, vulnerability audit (0), granularity (0 missing), secrets check ok, diagram gate on the 10 design diagrams, residue scan.
- Review: open one Plannotator round on this plan; stop rules per `workflow-planning` "Review loop" (max 3, repeat only while findings fall).
- Gates: every row exit 0; review decision `approved`; digest `shasum -a 256 -c` OK after the final edit.

### Step 5: Repo create, push, settings (main session, after user approval)

- Precondition: `shasum -a 256 -c {plan}.sha256` prints OK and the user has approved; `gh auth status` shows `mavasbel` with `repo` and `workflow` scopes.
- Commands and oracles:
  1. `gh repo create mavasbel-templates/dotnet-template --private --source /Users/mavasbel/Dev/repos/dotnet-showcase/worktrees/chore-dotnet-template --remote origin --push` → exit 0.
  2. `gh repo view mavasbel-templates/dotnet-template --json url,visibility,isTemplate,hasWikiEnabled,defaultBranchRef` → `visibility` PRIVATE, `defaultBranchRef.name` `main`.
  3. `gh repo edit mavasbel-templates/dotnet-template --template --enable-wiki=false` → repeat command 2: `isTemplate` true, `hasWikiEnabled` false.
  4. `git ls-remote origin refs/heads/main` equals `git rev-parse main`.
  5. `gh run list --repo mavasbel-templates/dotnet-template --limit 1` then `gh run watch <id> --exit-status` → conclusion success. On failure: read `gh run view <id> --log-failed`, fix in a new worktree step, never amend or force-push.
- History: push the existing showcase history (3 base commits + 4 feature commits), not a squashed 2-commit history; noted deviation from siblings, no functional effect.

### Step 6: Residue + close

- Remove worktree `chore-dotnet-template` after merging into `main` (fast-forward, user's merge choice asked first), delete `chore-dotnet-template`, run residue scan, delete scratch paths by absolute path with `test ! -e`, update session record Status to closed.

## Whole gate (template worktree)

| Check | Command | Expected |
|---|---|---|
| Format | `dotnet format --verify-no-changes` | exit 0 |
| Build | `dotnet build DotNetShowcase.sln -warnaserror` | exit 0 |
| Unit | `dotnet test tests/unit` | exit 0 |
| Component | `dotnet test tests/component` | exit 0 |
| Live | `dotnet test tests/live` | exit 0 |
| E2E | `dotnet test tests/e2e` | exit 0 |
| E2E coverage | coverlet report over Application, Infrastructure, Web | 100 % line and branch |
| Mutation | single Stryker config, unit+component tests | 100 % |
| Vulnerability audit | `dotnet list package --vulnerable --include-transitive` | 0 |
| Granularity | `scripts/check-granularity.sh` | missing 0 |
| Secrets | `bash scripts/check_secrets.sh` | `secrets check: ok` |
| Diagrams | gate per Diagrams-table file in `docs/design/` | all pass |
| Residue | before/after scan | only Retained remain |

## Retained

| Path | Reason |
|---|---|
| `/Users/mavasbel/Dev/repos/dotnet-showcase/**` tracked files | deliverable |
| `{scratch}/gate/summary.txt` | whole-gate evidence |
| Plannotator result file for the review round | review evidence |

## Open items

- The intermittent `E8_LockedStore_Bounded503ThenRetryChangesExactlyOneRow` failure (1 of 31 runs) is not fixed by this plan; CI may expose it. Handling: if CI fails on it, record the run log and return to planning.
