# Validation matrix

Each row ties a claim to the check that enforces it and to what was
really observed. "Real result" is from 2026-11-11 on the machine
described in `docs/PROGRESS.md`, unless marked otherwise. CI results are
blank until a workflow run exists.

| Claim | Enforcement or test | Command | Expected result | Real result | Evidence |
| --- | --- | --- | --- | --- | --- |
| The solution compiles with no warnings | Compiler, analyzers, warnings as errors (`Directory.Build.props`) | `dotnet build` | Build succeeded, 0 warnings | Build succeeded, 0 warnings, 0 errors | `docs/PROGRESS.md` |
| Code follows the formatting and style rules | `.editorconfig` | `dotnet format --verify-no-changes` | exit code 0 | exit code 0 | `docs/PROGRESS.md` |
| Domain rules hold (title, UTC, new items are open) | `WorkItemTests`, `UtcTimestampTests`, `WorkItemServiceTests` | `dotnet test --project tests/WorkItems.UnitTests` | all pass | 15 passed, 0 failed | `docs/PROGRESS.md` |
| The HTTP API returns the documented status codes against real PostgreSQL | `WorkItemEndpointsTests` with Testcontainers | `dotnet test --project tests/WorkItems.IntegrationTests` | all pass | 12 passed, 0 failed | `docs/PROGRESS.md` |
| Domain depends on no other layer; Application not on Infrastructure or Api; neither on EF Core | `LayerDependencyTests` (3 rules) | `dotnet test --project tests/WorkItems.ArchitectureTests` | all pass | passed | `docs/PROGRESS.md` |
| Endpoints do not use Infrastructure or EF Core; only `Program.cs` does | `LayerDependencyTests.Only_Program_in_Api_depends_on_Infrastructure`, `..._on_EF_Core` | same | all pass | passed (5 of 5 in the project) | `docs/PROGRESS.md` |
| A boundary violation fails a check | Same architecture rule, with `docs/evidence/boundary-violation.patch` applied | `git apply docs/evidence/boundary-violation.patch && dotnet test --project tests/WorkItems.ArchitectureTests` | test run fails and names the type | Build succeeded; test run failed, exit code 2; `WorkItemEndpoints does depend on WorkItemsDbContext` | `docs/evidence/boundary-violation-fail.txt` |
| Removing the violation makes the check pass | Same | `git apply -R docs/evidence/boundary-violation.patch && dotnet test --project tests/WorkItems.ArchitectureTests` | all pass | 5 passed, 0 failed | `docs/evidence/boundary-violation-pass.txt` |
| No secrets in git history | gitleaks 8.30 | `./scripts/check-secrets.sh` | exit code 0 | exit code 0, no leaks found | `docs/PROGRESS.md` |
| The secret scan fails when a secret is present | Same, in a throwaway clone with a planted fake AWS key | `gitleaks git . --no-banner --redact --exit-code 1` | exit code 1 | clean clone: exit code 0; with planted key: 2 leaks, exit code 1 | `docs/PROGRESS.md` (clone deleted; the fake key was never in this repository) |
| No package has a known vulnerability | `scripts/check-vulnerabilities.sh` reads the JSON report and sets the exit code | `./scripts/check-vulnerabilities.sh` | exit code 0 with an online source | **Not verified.** No online package source on the build machine | none yet |
| The vulnerability check does not pass when it cannot audit | Guard in the same script | `./scripts/check-vulnerabilities.sh --source ~/.nuget/packages` | exit code 2 | Before the guard: printed "No vulnerable packages found", exit code 0 (a misleading pass). After: exit code 2 | `docs/PROGRESS.md` |
| The vulnerability check fails when a vulnerable package is present | Same script | needs an online source and a known-vulnerable package | exit code 1 | **Not verified** | none yet |
| Restore fails on a vulnerable package | `NuGetAudit`, `NuGetAuditMode=all`, `NuGetAuditLevel=low`, warnings as errors | `dotnet restore` | NU190x error | **Not verified** (needs an online source) | none yet |
| Baseline sets up and runs from the README | Manual run of the README steps | see `README.md` | API answers on port 5080 | Steps run in the working directory; all endpoints answered as documented. Fresh clone ran build, format and tests only | `docs/PROGRESS.md` |
| CI runs every check above on pull requests and pushes to `main` | `.github/workflows/ci.yml` | GitHub Actions | both jobs green | **Not verified.** The workflow has not run; no remote exists | none yet |
| A failing check blocks a merge | GitHub ruleset requiring the two CI status checks | see `docs/required-checks.md` | merge blocked | **Not verified.** No ruleset exists | none yet |

## What is still only guidance

These are written in `AGENTS.md` and nothing fails if they are broken:

- Business rules belong in the domain, not in services or endpoints.
- The clock is read only through `TimeProvider`.
- Existing migrations are not edited.
- File and test naming conventions beyond what `.editorconfig` covers.

A human reviewer is the check for these.
