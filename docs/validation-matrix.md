# Validation matrix

Each row ties a claim to the check that enforces it and to what was
really observed. "Real result" was observed locally on 2026-11-11
(macOS, .NET SDK 10.0.203) unless marked otherwise. Where the evidence
for a local result is a CI log, the same check gave the same result in
that run. CI results are from the private repository the sample was
developed in, unless a row names this public one. Its pull request and
run numbers identify them; they do not exist in this repository.

| Claim | Enforcement or test | Command | Expected result | Real result | Evidence |
| --- | --- | --- | --- | --- | --- |
| The solution compiles with no warnings | Compiler, analyzers, warnings as errors (`Directory.Build.props`) | `dotnet build` | Build succeeded, 0 warnings | Build succeeded, 0 warnings, 0 errors | `docs/evidence/ci-main-pass.txt` (CI run 43109574793) |
| Code follows the formatting and style rules | `.editorconfig` | `dotnet format --verify-no-changes` | exit code 0 | exit code 0 | `docs/evidence/ci-main-pass.txt` (CI run 43109574793) |
| Domain rules hold (title, UTC, new items are open, completion is idempotent) | `WorkItemTests`, `UtcTimestampTests`, `WorkItemServiceTests` | `dotnet test --project tests/WorkItems.UnitTests` | all pass | 21 passed, 0 failed | `docs/evidence/ci-main-pass.txt` (CI run 43109574793) |
| The HTTP API returns the documented status codes against real PostgreSQL | `WorkItemEndpointsTests` with Testcontainers | `dotnet test --project tests/WorkItems.IntegrationTests` | all pass | 18 passed, 0 failed | `docs/evidence/ci-main-pass.txt` (CI run 43109574793) |
| Domain depends on no other layer; Application not on Infrastructure or Api; neither on EF Core | `LayerDependencyTests` (3 rules) | `dotnet test --project tests/WorkItems.ArchitectureTests` | all pass | passed | `docs/evidence/ci-main-pass.txt` (CI run 43109574793) |
| Endpoints do not use Infrastructure or EF Core; only `Program.cs` does | `LayerDependencyTests.Only_Program_in_Api_depends_on_Infrastructure`, `..._on_EF_Core` | same | all pass | passed (5 of 5 in the project) | `docs/evidence/ci-main-pass.txt` (CI run 43109574793) |
| A boundary violation fails a check | Same architecture rule, with `docs/evidence/boundary-violation.patch` applied | `git apply docs/evidence/boundary-violation.patch && dotnet test --project tests/WorkItems.ArchitectureTests` | test run fails and names the type | Build succeeded; test run failed, exit code 2; `WorkItemEndpoints does depend on WorkItemsDbContext` | `docs/evidence/boundary-violation-fail.txt` |
| Removing the violation makes the check pass | Same | `git apply -R docs/evidence/boundary-violation.patch && dotnet test --project tests/WorkItems.ArchitectureTests` | all pass | 5 passed, 0 failed | `docs/evidence/boundary-violation-pass.txt` |
| gitleaks finds no secret in git history | gitleaks 8.30 | `./scripts/check-secrets.sh` | exit code 0 | exit code 0, no leaks found | `docs/evidence/ci-main-pass.txt` (CI run 43109574793) |
| The secret scan fails when a secret is present | Same, in a throwaway clone with a planted fake AWS key | `gitleaks git . --no-banner --redact --exit-code 1` | exit code 1 | clean clone: exit code 0; with planted key: 2 leaks, exit code 1 | `docs/evidence/secret-scan-planted-key.txt` (clone deleted; the fake key was never in this repository) |
| The secret scan does not pass when there is nothing to scan | Guard at the top of `scripts/check-secrets.sh` | `./scripts/check-secrets.sh` in a folder with no git history, and in a new repository with no commits | exit code 2 | Before the guard: gitleaks reported "0 commits scanned" and "no leaks found", exit code 0 (a misleading pass). After: exit code 2 in both cases | `docs/evidence/clean-room-from-archive.txt` |
| No known vulnerability is reported for any package | `scripts/check-vulnerabilities.sh` reads the JSON report and sets the exit code | `./scripts/check-vulnerabilities.sh` | exit code 0 when nuget.org was consulted | CI run 43092235771: "No vulnerable packages found.", step passed. With the nuget.org guard, CI run 46989843687 on commit `11647bf`: the same message, step passed. With `NuGet.Config` naming the audit source, CI run 47040113805 on commit `4b616d2`: the same message, step passed. Not runnable on the build machine (nuget.org is not reachable from it) | GitHub Actions runs 43092235771, 46989843687, 47040113805 |
| The vulnerability check does not pass when it cannot audit | The script exits 2 when the report cannot be produced, is not in the expected format, lists problems, or did not consult nuget.org | `./scripts/check-vulnerabilities.sh --source ~/.nuget/packages` on a machine that cannot reach nuget.org | exit code 2 | Before any guard: printed "No vulnerable packages found", exit code 0 (a misleading pass). On 2026-12-02, with `NuGet.Config` naming nuget.org as the audit source: "The vulnerability report could not be produced", exit code 2 | `docs/evidence/vulnerability-guard-offline.txt`. Before: observed, no saved output |
| The script rejects a report it cannot trust | Format, problem and source checks in the script | `./scripts/test-check-vulnerabilities.sh` (11 saved reports: clean, vulnerable, not JSON, missing or empty fields, unknown version, problems, wrong source, no file) | each case exits with its expected code | 11 of 11 as expected, locally on 2026-12-02 and in CI run 47040113805. The saved reports are hand-written, not real output | `docs/evidence/vulnerability-script-tests.txt` |
| Restore fails when the audit source cannot supply vulnerability data | `auditSources` in `NuGet.Config`, with warnings as errors | `dotnet restore` with the audit source unreachable, and with a local folder as the audit source | NU1900 or NU1905 error | Unreachable: `NU1900` and `NU1905`, exit code 1. Local folder: `NU1905`, exit code 1. The script exited 2 in both cases | `docs/evidence/vulnerability-audit-source-failures.txt` |
| With the audit source configured, a vulnerable package still fails both layers | `NuGet.Config`, restore auditing and the script | CI on branch `demo/vulnerable-package-audit-source` (pull request 12, closed unmerged) | Restore fails; with restore auditing off, the script fails | Run 47040369650: `error NU1903` at Restore in both jobs. Run 47040491837, restore auditing off: Restore passed, the script reported 5 vulnerable packages and exited 1 | `docs/evidence/ci-vulnerable-package-audit-source.txt` |
| The vulnerability check fails when a vulnerable package is present | Same script | CI on branch `demo/vulnerable-package` (Newtonsoft.Json 12.0.3, restore auditing turned off) | exit code 1 | CI run 43092854340: "Vulnerable packages found: 5", advisory GHSA-5crp-9r3c-p9vr listed, exit code 1 | `docs/evidence/ci-vulnerable-package-script-fail.txt` |
| Restore fails on a vulnerable package | `NuGetAudit`, `NuGetAuditMode=all`, `NuGetAuditLevel=low`, warnings as errors | `dotnet restore` in CI on branch `demo/vulnerable-package` | NU190x error | CI run 43092599983: `error NU1903` for Newtonsoft.Json 12.0.3, Restore step failed in both jobs | `docs/evidence/ci-vulnerable-package-restore-fail.txt` |
| The sample sets up and runs from the README, starting from a copy with no git history | The README steps, in an empty folder holding an archive of `main` | see `README.md`; in CI, `.github/workflows/clean-room.yml` | every step succeeds and each endpoint returns its documented status code | Locally on 2026-12-03, from an archive of `474b2c5`: build 0 warnings, migration applied, all twelve requests returned the documented codes, 44 tests passed, format check exit code 0. Four steps differed because that machine cannot reach nuget.org; the evidence file lists them. In CI, run 47158245019 of the clean-room workflow on commit `7e5dfa1`, in this public repository, ran the README steps unchanged and every step succeeded | `docs/evidence/clean-room-from-archive.txt` |
| CI runs every check above on pull requests and pushes to `main` | `.github/workflows/ci.yml` | GitHub Actions, pull request 1 | both jobs green | Run 43092235771 (before the history rewrite) and run 43100749302 on commit `80eff05`: `Build and test` passed (15 unit, 5 architecture, 12 integration), `Security checks` passed | GitHub Actions runs 43092235771, 43100749302 |
| CI passes with the completion feature | `.github/workflows/ci.yml` | GitHub Actions, pull request 4 | both jobs green | Run 43093718501 (before the history rewrite) and run 43100723470 on commit `41c17c4`: both jobs passed (21 unit, 5 architecture, 18 integration) | GitHub Actions runs 43093718501, 43100723470 |
| A boundary violation fails CI | Architecture tests step in `Build and test` | CI on branch `demo/boundary-violation` (pull request 2) | job fails | Run 43092587869: `Build and test` failed at "Architecture tests", exit code 2; `Security checks` passed | `docs/evidence/ci-boundary-violation-fail.txt` |
| A failing check blocks a merge | GitHub ruleset requiring the two CI status checks | see `docs/required-checks.md` | merge blocked | In this public repository on 2026-12-03, pull request 1 with the boundary-violation patch: `Build and test` failed (run 47154591501), merge state `BLOCKED`, and `gh pr merge` was refused: "the base branch policy prohibits the merge". With the patch reversed: both jobs passed (run 47155225623), merge state `CLEAN` | `docs/evidence/blocked-merge.txt` |

## What is still only guidance

These are written in `AGENTS.md` and nothing fails if they are broken:

- Business rules belong in the domain, not in services or endpoints.
- The clock is read only through `TimeProvider`.
- Existing migrations are not edited.
- File and test naming conventions beyond what `.editorconfig` covers.
- Endpoints call `IWorkItemService`, not `IWorkItemRepository`. The
  interface belongs to Application, so the architecture tests do not see
  an endpoint that uses it.
- A change does not edit the checks that judge it. `.github/CODEOWNERS`
  names an owner for them; making that owner's review mandatory is not
  verified (`docs/required-checks.md`).

A human reviewer is the check for these.

## Known limits

- Concurrent completion of the same work item is not guarded and not
  tested. See `docs/DECISIONS.md` (D17).
- The architecture tests read type dependencies from the compiled
  assemblies. They do not read `.csproj` files, so a project reference
  that no code uses passes.
- The secret scan reads git history. It does not see untracked or
  ignored files such as `.env`.
- The vulnerability script trusts nuget.org to serve vulnerability data
  and refuses any other source.
- Restore auditing takes its audit source from `NuGet.Config`. Setting
  the `RestoreSources` property or environment variable replaces it:
  restore then audited nothing here and printed no warning. The script
  does not depend on that setting. See `docs/DECISIONS.md` (D14).
