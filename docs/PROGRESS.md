# Progress

Results below were observed on the dates given. Nothing is recorded as
passing unless the command was run and its output read.

## Session 1: 2026-11-11, Phase 1 (baseline)

### Environment

| Tool | Version |
| --- | --- |
| OS | macOS 27.0.1, arm64 |
| .NET SDK | 10.0.203 (ASP.NET Core runtime 10.0.7) |
| Docker | client 28.0.0, engine 29.7.2 (Docker Desktop) |
| PostgreSQL image | `postgres:17.6` |
| Git | 2.38.1 |
| gitleaks | installed via Homebrew |
| Agent | Claude Code, model `claude-fable-5-2` |

Packages (exact pins in `Directory.Packages.props`): EF Core 10.0.14,
Npgsql EF Core provider 10.0.3, Microsoft.AspNetCore.OpenApi 10.0.14,
Microsoft.AspNetCore.Mvc.Testing 10.0.14, Testcontainers.PostgreSql
4.16.0, xunit.v3 4.0.2, TngTech.ArchUnitNET.xUnitV3 0.13.5.
Local tool: dotnet-ef 10.0.2.

### Completed

- Git repository on `main`, signed commits (see DECISIONS D3). Brief
  moved to `PROJECT_BRIEF.md`.
- Solution `WorkItems.slnx` with four `src` and three `tests` projects.
- Baseline API: `GET /health`, `POST /work-items`,
  `GET /work-items/{id}`, `GET /work-items`, OpenAPI document.
- EF Core migration `InitialCreate`; local PostgreSQL via
  `docker compose`.
- `README.md`, `AGENTS.md`, `CLAUDE.md`, `docs/architecture.md`,
  `docs/DECISIONS.md`, and three skills under `.claude/skills/`.
- MIT `LICENSE` (author approved).
- The completion endpoint is **not** implemented, as required.

### Commands run and results

Run in the working directory unless noted.

| Command | Result |
| --- | --- |
| `dotnet --version` | 10.0.203 |
| `dotnet build` | Build succeeded, 0 warnings, 0 errors |
| `dotnet format --verify-no-changes` | exit code 0 |
| `dotnet test` | total 20, failed 0, succeeded 20, skipped 0 (11 unit, 3 architecture, 6 integration) |
| `docker compose up -d --wait` | container healthy |
| `dotnet ef migrations add InitialCreate ...` | migration generated |
| `dotnet ef database update ...` | Done; table `work_items` created |
| `dotnet run --project src/WorkItems.Api` | listening on `http://localhost:5080` |
| `gitleaks git . --staged` | no leaks found |
| `gitleaks dir .` | 1 finding: the local, gitignored `.env`. No tracked file flagged |
| `git log --format='%G? %ae'` | every commit `G` with the noreply address |

Smoke test with `curl` against the running API:

| Request | Observed |
| --- | --- |
| `GET /health` | 200 `Healthy` |
| `GET /health` with the database container stopped | 503 `Unhealthy` |
| `POST /work-items` with a title | 201, `Location` header, JSON body |
| `GET /work-items/{id}` for that ID | 200, body identical to the create response |
| `GET /work-items` | 200, array containing the item |
| `POST /work-items` with a blank title | 400 `application/problem+json`, `errors.title` |
| `POST /work-items` with a 201-character title | 400 |
| `POST /work-items` with malformed JSON | 500 at first (bug), 400 after the fix in DECISIONS D9 |
| `GET /work-items/{unknown id}` | 404 `application/problem+json` |
| `GET /work-items/not-a-guid` | 404 |
| `GET /openapi/v1.json` | OpenAPI 3.1.1 with `/work-items` and `/work-items/{id}` |

Checks that the checks work:

- A temporary architecture test asserting that Infrastructure must not
  depend on Application **failed** and named the offending types, with
  NetArchTest and again with ArchUnitNET. The temporary test was removed.
  This is not the article's recorded fail-then-fix cycle; that is Phase 2.

Fresh-clone check: `git clone` into a temporary directory, then
`dotnet tool restore`, `dotnet build`, `dotnet format --verify-no-changes`
and `dotnet test`. See "Fresh-clone result" below.

### Issues found

1. **nuget.org is unreachable on this machine.** Restores ran offline
   from the local cache, apart from ArchUnitNET (DECISIONS D10). A
   restore from nuget.org is untested.
2. **Malformed JSON returned 500.** Fixed and tested (DECISIONS D9).
3. **Stray `bin\Debug` folder.** `dotnet ef` 10.0.2 writes a folder whose
   name contains a literal backslash under `src/WorkItems.Api` on macOS.
   It was committed once by mistake, removed by amending that local
   commit, and is now ignored in `.gitignore`.
4. **Port 5432 was already in use here.** The local `.env` sets
   `POSTGRES_PORT=55432`. The committed default stays 5432.
5. `dotnet-ef` 10.0.2 warns that it is older than EF Core 10.0.14.

### Not verified

- Restore, build and test on a machine with normal nuget.org access.
- The README database steps from a fresh clone. They were run in the
  working directory; the fresh clone ran build, format and tests only.
- NuGet vulnerability audit (needs an online source).
- Anything on GitHub. No remote exists.
- Windows or Linux.

### Open items for the author

- Review the proposed completion semantics in DECISIONS D11.
- Run the README once on a personal machine to confirm a nuget.org
  restore, and bump `dotnet-ef` to match EF Core.
- Phase 2 needs a decision on a private GitHub repository for real CI
  runs.
- Phase 3 needs the CODE DOCX template in `editorial-inputs/`.

### Next actions (Phase 2, when asked)

Full test suites; an architecture rule that only `Program.cs` may use
Infrastructure; analyzer, dependency-audit and secret-scan enforcement;
GitHub Actions; `docs/validation-matrix.md`; the recorded fail-then-fix
cycle; the completion feature through Claude Code with a real transcript.

### Fresh-clone result

Clone of commit `7e300ae` in a temporary directory, offline restore:
tool restore succeeded; `dotnet build` 0 warnings, 0 errors;
`dotnet format --verify-no-changes` exit code 0; `dotnet test` total 20,
failed 0, succeeded 20, skipped 0. The clone's working tree stayed clean.

### Baseline

Tag `baseline-v1` (signed) marks the state before the completion
endpoint. `git checkout baseline-v1` reproduces it.
