# AGENTS.md

Context for AI coding agents working in this repository. Humans can read it too.

This file is guidance. It is not enforcement. The tests and checks listed
under "Verify" are what decide whether a change is acceptable. Run them
before you report that a change is done.

## What this is

Work Items API: a small ASP.NET Core Minimal API on .NET 10 that tracks
work items in PostgreSQL through EF Core.

## Layout

| Path | Role | May reference |
| --- | --- | --- |
| `src/WorkItems.Domain` | Entities and business rules | nothing |
| `src/WorkItems.Application` | Use cases, contracts, repository interfaces | Domain |
| `src/WorkItems.Infrastructure` | EF Core, PostgreSQL, repositories, migrations | Application, Domain |
| `src/WorkItems.Api` | HTTP endpoints and startup wiring | Application; Infrastructure only in `Program.cs` |
| `tests/WorkItems.UnitTests` | Domain and service tests, no I/O | Domain, Application |
| `tests/WorkItems.IntegrationTests` | HTTP tests against real PostgreSQL | Api |
| `tests/WorkItems.ArchitectureTests` | Dependency-direction tests | all `src` projects |

More detail: `docs/architecture.md`. Recorded choices: `docs/DECISIONS.md`.

## Rules

1. Business rules live in `WorkItems.Domain`. A rule about what a work item
   may do is a method on `WorkItem`, not code in an endpoint or repository.
2. Endpoints call `IWorkItemService`. They never use `WorkItemsDbContext`,
   a repository, or any `WorkItems.Infrastructure` type.
3. `Program.cs` is the only Api file that references Infrastructure.
4. Domain and Application never reference EF Core or Npgsql.
5. Get the current time from the injected `TimeProvider`. Do not call
   `DateTime.Now`, `DateTime.UtcNow` or `DateTimeOffset.UtcNow`.
6. Timestamps are UTC `DateTimeOffset` values. Property names end in `Utc`.
7. Expected failures (validation, not found) return a `ServiceResult` error
   from the service and an RFC 9457 problem response from the endpoint.
   Do not throw for them outside the domain.
8. No secrets in the repository. Connection strings come from user-secrets
   or environment variables, never from `appsettings*.json`.

## Naming

- One public type per file; the file is named after the type.
- Async methods end in `Async` and take a `CancellationToken` last.
- Routes are lowercase and hyphenated: `/work-items/{id}`.
- Database tables and columns are `snake_case`, set in
  `WorkItemConfiguration`.
- Test methods read as sentences with underscores:
  `Create_rejects_a_missing_title`.

## Commands

Run from the repository root.

```bash
dotnet tool restore                 # once per clone; installs dotnet-ef
dotnet build                        # warnings are errors
dotnet format --verify-no-changes   # formatting and code style
dotnet test                         # all tests; integration needs Docker
dotnet test --project tests/WorkItems.UnitTests
dotnet test --project tests/WorkItems.ArchitectureTests
dotnet test --project tests/WorkItems.IntegrationTests
./scripts/check-secrets.sh          # gitleaks over git history
./scripts/check-vulnerabilities.sh  # NuGet audit; needs nuget.org
docker compose up -d --wait         # local PostgreSQL
dotnet run --project src/WorkItems.Api   # http://localhost:5080
```

Add a migration after changing the EF Core model:

```bash
dotnet ef migrations add <Name> \
  --project src/WorkItems.Infrastructure \
  --startup-project src/WorkItems.Api \
  --output-dir Persistence/Migrations
```

## Verify

A change is done only when all three pass:

```bash
dotnet build
dotnet format --verify-no-changes
dotnet test
```

If a check fails, fix the code. Do not weaken, skip or delete the check.

## Commits

Messages follow Conventional Commits 1.0.0: `<type>(<scope>): <description>`,
lower case, present tense, no trailing period. `.gitmessage` lists the
types and scopes. Examples:

```text
feat(api): add POST /work-items/{id}/complete
fix(api): return 400 for an unreadable request body
test(arch): allow only Program.cs in Api to use Infrastructure
```

Changing a route, status code or response shape is a breaking change:
mark it with `!` or a `BREAKING CHANGE:` footer.

## Do not change without asking

- Existing files in `src/WorkItems.Infrastructure/Persistence/Migrations`.
  Add a new migration instead.
- `global.json`, `Directory.Build.props`, `Directory.Packages.props`
  (SDK pin, warning policy, package versions).
- `tests/WorkItems.ArchitectureTests` rules, and `.editorconfig`.
- `.github/workflows/` and `scripts/` (the CI checks).
- `LICENSE`.

## Skills

Step-by-step procedures live in `.agents/skills/<name>/SKILL.md`. They
are plain Markdown. When a task matches a row below, read that file
first and follow its steps.

| Skill | Use it when | File |
| --- | --- | --- |
| `implement-feature` | adding an endpoint or business rule, or changing what an endpoint does | `.agents/skills/implement-feature/SKILL.md` |
| `add-tests` | testing a change, covering a missing case, or enforcing a new architecture rule | `.agents/skills/add-tests/SKILL.md` |
| `review-change` | before a commit or pull request, or when asked to review a change | `.agents/skills/review-change/SKILL.md` |

## Reporting

- Before reporting a change as done, run the three "Verify" commands and
  quote their real results.
- Integration tests need Docker running. If it is not, say so; do not
  report those tests as passed.
- Do not write sample output you did not observe. Copy it from a real
  run, or say it was not run.
