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

- Git repository on `main`, signed commits (see DECISIONS D3). The
  project brief is a local, gitignored file.
- Solution `WorkItems.slnx` with four `src` and three `tests` projects.
- Baseline API: `GET /health`, `POST /work-items`,
  `GET /work-items/{id}`, `GET /work-items`, OpenAPI document.
- EF Core migration `InitialCreate`; local PostgreSQL via
  `docker compose`.
- `README.md`, `AGENTS.md`, `CLAUDE.md`, `docs/architecture.md`,
  `docs/DECISIONS.md`, and three skills under `.claude/skills/`
  (layout later changed; see DECISIONS D18).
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

Clone of commit `ac07591` in a temporary directory, offline restore:
tool restore succeeded; `dotnet build` 0 warnings, 0 errors;
`dotnet format --verify-no-changes` exit code 0; `dotnet test` total 20,
failed 0, succeeded 20, skipped 0. The clone's working tree stayed clean.

### Baseline

Tag `baseline-v1` (signed) marks the state before the completion
endpoint. `git checkout baseline-v1` reproduces it.

## Session 2: 2026-11-11, Phase 2 (guardrails, CI, feature)

Same environment as Session 1, plus: GitHub Actions `ubuntu-24.04`
runners, `actions/checkout` v7.0.1 and `actions/setup-dotnet` v6.1.0
(pinned by commit SHA), gitleaks 8.30.1 in CI (8.30.0 locally),
Claude Code 2.1.322.

### Completed

- Architecture rules that only `Program.cs` in Api may use
  Infrastructure or EF Core.
- Tests grew from 20 to 32, then to 44 with the feature
  (21 unit, 5 architecture, 18 integration).
- `scripts/check-secrets.sh`, `scripts/check-vulnerabilities.sh`,
  NuGet audit settings, `.github/workflows/ci.yml`.
- `docs/validation-matrix.md`, `docs/required-checks.md`,
  `docs/demonstration.md`, evidence under `docs/evidence/`.
- Private repository `jimmykurian/agent-ready-repositories`
  (author approved). `main` and tag `baseline-v1` pushed.
- Completion endpoint implemented by a separate headless Claude Code
  session and verified independently (DECISIONS D11, D15).

### Results

| What | Result |
| --- | --- |
| Local `dotnet build`, `dotnet format --verify-no-changes`, `dotnet test` on the feature branch | 0 warnings; exit code 0; 44 passed, 0 failed |
| Local fail-then-fix of the boundary rule | failed with the patch, passed without it (`docs/evidence/boundary-violation-*.txt`) |
| Secret scan exit codes, throwaway clone | 0 clean, 1 with a planted fake key |
| CI, pull request 1 (guardrails and CI), run 43092235771 | both jobs passed |
| CI, pull request 2 (boundary violation), run 43092587869 | `Build and test` failed at "Architecture tests" as intended |
| CI, pull request 3 (vulnerable package), run 43092599983 | both jobs failed at "Restore" with `NU1903` as intended |
| CI, pull request 3 with restore auditing off, run 43092854340 | `Security checks` failed in the audit script, exit code 1, as intended |
| CI, pull request 4 (completion feature), run 43093718501 on commit `d3b8fa9` | both jobs passed: 21 unit, 5 architecture, 18 integration; no vulnerable packages; no leaks |
| Live calls to the completion endpoint | 200, 200 unchanged, 404, 404, as documented |

### Issues found

1. The vulnerability script first reported "No vulnerable packages
   found" offline. Fixed with a guard (D14).
2. The headless agent wrote an invented sample response into
   `README.md`. Corrected with a real one; described in
   `docs/demonstration.md`.
3. GitHub refused the ruleset on the private repository (D13).
4. The headless agent reported a concurrency gap: two simultaneous
   first completions can both succeed, and the later timestamp is kept.
   Untested and not fixed.

### Not verified

- A required-checks ruleset, and therefore any blocked merge.
- The README database steps from a fresh clone on another machine.
- Author review of the feature diff and of `docs/demonstration.md`.
- Windows.

### Open items for the author

- Review and merge (or not) pull request 1, then the feature pull
  request. Nothing has been merged.
- Demo pull requests 2 and 3 are closed, unmerged; their branches remain
  as evidence.
- Phase 3 needs the CODE DOCX template in `editorial-inputs/`.

## Session 3: 2026-11-11, history rewrite and commit convention

- Added `.gitmessage` and a "Commits" section in `AGENTS.md`
  (DECISIONS D16).
- Rebuilt all commits with Conventional Commits messages and without the
  project brief. Before moving any branch, each rewritten branch tip was
  compared with the original: the only differing file was the brief, no
  commit touched the brief, and every commit had a good signature.
- Force-pushed `main`, both pull request branches, both demo branches
  and the `baseline-v1` tag.

Commit hashes in this file and in the other docs are the new ones. CI
runs recorded in Session 2 ran on the old hashes, with the same file
contents apart from the brief:

| Old | New | Subject |
| --- | --- | --- |
| `ae1f169` | removed | add project brief |
| `1826f5e` | `0b29e1b` | feat(api): add baseline work items API with PostgreSQL persistence |
| `b4b3464` | `dd3ef07` | feat(agents): add agent context, skills and seeded tests |
| `7e300ae` | `ac07591` | test(arch): use ArchUnitNET and add decisions and progress docs |
| `0074e7c` | `ae1dca0` | docs: record fresh-clone verification for the baseline (`baseline-v1`) |
| `0c0652b` | `d0b4a6c` | test(arch): allow only Program.cs in Api to use Infrastructure |
| `03bd9c1` | `135ead8` | ci: add workflow, security check scripts and validation matrix |
| `02f16c0` | `80eff05` | docs: record approved completion endpoint semantics |
| `a915161` | `2c68b7a` | feat(api): add POST /work-items/{id}/complete |
| `19ad8dd` | `d3b8fa9` | docs: record demonstration, CI evidence and Phase 2 results |
| `27d18b1` | `d9c69ca` | docs: record the feature pull request's CI run |
| `57f7629` | `4cc828b` | chore(demo): read the database from an endpoint |
| `15f9a08` | `31a5454` | chore(demo): add a package with a known vulnerability |
| `240acb2` | `4a975ec` | chore(demo): turn off restore auditing |

### Decided this session

- Ruleset: document only (D13).
- Concurrent completion: stated as a known limit, not fixed (D17).
- Merging: the author reviews and merges pull requests 1 and 4.

### Still open

- Author review of the feature diff and `docs/demonstration.md`.
- Phase 3 needs the CODE DOCX template in `editorial-inputs/`.

### CI after the rewrite: not verified

After the force-push at 20:19 UTC, GitHub created runs for both pull
requests (43095370497, 43095371142, 43095371424, 43095371564) and they
stayed "queued" with no jobs for over ten minutes. Cancelling returned
"Cannot cancel a workflow run that is completed"; re-running returned
"This workflow is already running". Closing and reopening pull request 1
created run 43096682940, which also stayed queued with no jobs. GitHub's
status page reported all systems operational, and Actions is enabled
for the repository.

Cause, found at 21:04 UTC: a GitHub outage. githubstatus.com listed an
open incident, "Impact across multiple GitHub products including
Actions, Pages, and Copilot products" (opened 20:48 UTC, Actions marked
major outage), after a webhooks incident from 20:22 to 20:26 UTC. The
first stuck runs were created at 20:19 UTC. Account billing was checked
and ruled out: Actions compute showed $0.11 used of $12.00 included for
the month. The runs need re-triggering once the incident is resolved. Until a run completes, the
rewritten commits have **no CI result**. Their file contents match the
commits that passed in runs 43092235771 and 43094018085, apart from the
removed brief, the commit template and doc edits. Locally on the final
commit: see the next entry.

Local checks on the rewritten history (commit `366d236` plus this
entry): `dotnet build` 0 warnings, 0 errors; `dotnet format
--verify-no-changes` exit code 0; `dotnet test` total 44, failed 0,
succeeded 44, skipped 0; `./scripts/check-secrets.sh` no leaks found.

### CI after the rewrite: verified

Once GitHub reported the incident as resolved, CI ran normally on the
rewritten history:

| Pull request | Commit | Run | Result |
| --- | --- | --- | --- |
| 1 (guardrails and CI) | `80eff05` | 43100749302 | `Build and test` passed, `Security checks` passed |
| 4 (completion feature) | `41c17c4` | 43100723470 | `Build and test` passed, `Security checks` passed |

The six runs created during the outage are still shown as queued and
never ran. Later doc-only commits re-run CI; the pull request page shows
the latest result.

## Session 4: 2026-11-11, after pull request 1 was merged

- The author squash-merged pull request 1 at 21:37 UTC as `b84e359` on
  `main`. Its content is identical to the branch tip `80eff05`.
- `main` was merged into the feature branch and pull request 4
  retargeted to `main`. The merge conflicted in five files because the
  squash commit and the branch both carried the Phase 2 changes; it was
  resolved to the branch's content, verified identical to before the
  merge. No force-push was used.
- Pull request titles follow Conventional Commits, since they become the
  squash commit subjects.

After a squash-merge, `main` holds one commit per pull request; the
individual commits stay visible on each pull request's Commits tab.

## Session 5: 2026-11-11, tool-neutral layout and second demonstration

- The author squash-merged pull request 4 at 22:10 UTC as `b9609b2`.
  CI run 43109574793 on `main` passed both jobs. Local `main`: build
  0 warnings, format exit code 0, 44 tests passed.
- Layout change (DECISIONS D18): `CLAUDE.md` removed, skills moved to
  `.agents/skills/`, `.claude/` gitignored, `AGENTS.md` gained a skills
  table and a Reporting section.
- Checked before changing: Anthropic's memory documentation, and tests
  on Claude Code 2.1.322 of which files and skill folders are loaded.
- Second demonstration run on the new layout. A first attempt in a git
  worktree was discarded because the session could read notes outside
  the repository. The repeat in a plain clone was clean: 45 tests passed
  when re-run independently. Branch `demo/rerun-neutral-layout`
  (`2bfc689`) holds its code, unmerged. See `docs/demonstration.md`.

### Not verified

- The live API was not called for the second run's code.
- Claude Code versions before 2.1.277, and other agents, were not tried.
