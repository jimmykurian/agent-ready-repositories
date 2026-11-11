# Work Items API: an agent-ready repository

A small ASP.NET Core Minimal API that tracks work items in PostgreSQL. It
is the sample for an article on preparing a repository for AI coding
agents: written context (`AGENTS.md`), reusable skills
(`.agents/skills/`), and tests that enforce the rules.

## Prerequisites

- .NET SDK 10.0.203 or a later 10.0 feature band (pinned in `global.json`)
- Docker, running (local database and integration tests)
- Git

No cloud account is needed.

## Set up

Run everything from the repository root.

```bash
dotnet tool restore
dotnet build
```

### Set up the database

1. Create your local settings and choose a password:

   ```bash
   cp .env.example .env
   ```

   Edit `.env` and replace `change-me`. The file is gitignored.

2. Start PostgreSQL 17:

   ```bash
   docker compose up -d --wait
   ```

3. Give the API its connection string, using the same password. It goes
   in .NET user-secrets, outside the repository:

   ```bash
   dotnet user-secrets set "ConnectionStrings:WorkItems" \
     "Host=localhost;Port=5432;Database=workitems;Username=workitems;Password=YOUR_PASSWORD" \
     --project src/WorkItems.Api
   ```

   If you changed `POSTGRES_PORT` in `.env`, use that port here.

4. Apply the migrations:

   ```bash
   dotnet ef database update \
     --project src/WorkItems.Infrastructure \
     --startup-project src/WorkItems.Api
   ```

## Run

```bash
dotnet run --project src/WorkItems.Api
```

The API listens on `http://localhost:5080`.

## Endpoints

| Method | Route | Success | Errors |
| --- | --- | --- | --- |
| GET | `/health` | 200 `Healthy` | 503 if the database is unreachable |
| POST | `/work-items` | 201 with the item and a `Location` header | 400 if the title is blank or over 200 characters, or the body is not valid JSON |
| GET | `/work-items/{id}` | 200 with the item | 404 if the ID is unknown |
| POST | `/work-items/{id}/complete` | 200 with the item; `status` is `Completed` and `completedAtUtc` is set. No request body | 404 if the ID is unknown |
| GET | `/work-items` | 200 with an array, oldest first | |
| GET | `/openapi/v1.json` | 200 OpenAPI document | |

Errors are `application/problem+json` (RFC 9457).

Completing is idempotent. Completing an item that is already completed
returns 200 with the item unchanged, so `completedAtUtc` keeps the time
of the first completion and a retry is safe. The reasoning is in
`docs/DECISIONS.md`, D11.

### Sample request and response

```bash
curl -i -X POST http://localhost:5080/work-items \
  -H 'Content-Type: application/json' \
  -d '{"title":"Write the article outline"}'
```

```http
HTTP/1.1 201 Created
Content-Type: application/json; charset=utf-8
Location: /work-items/01a1cc1f-9997-796b-bfd5-02680accf69d

{"id":"01a1cc1f-9997-796b-bfd5-02680accf69d","title":"Write the article outline","status":"Open","createdAtUtc":"2026-11-11T19:39:45.431297+00:00","completedAtUtc":null}
```

More requests are in `src/WorkItems.Api/WorkItems.Api.http`.

## Test

```bash
dotnet test
```

This runs three projects:

| Project | What it checks | Needs Docker |
| --- | --- | --- |
| `tests/WorkItems.UnitTests` | Domain rules and the application service | no |
| `tests/WorkItems.ArchitectureTests` | Which layer may depend on which | no |
| `tests/WorkItems.IntegrationTests` | The HTTP API against a real PostgreSQL container | yes |

The integration tests start their own PostgreSQL container with
Testcontainers. They do not use the database from `docker compose`.

Check formatting and code style:

```bash
dotnet format --verify-no-changes
```

Security checks (the first needs [gitleaks](https://github.com/gitleaks/gitleaks),
the second needs `jq` and access to nuget.org):

```bash
./scripts/check-secrets.sh
./scripts/check-vulnerabilities.sh
```

The same checks run in GitHub Actions (`.github/workflows/ci.yml`). To
make them block merges, see `docs/required-checks.md`.

## Repository map

| Path | Purpose |
| --- | --- |
| `AGENTS.md` | Rules, commands and definition of done for any coding agent |
| `.agents/skills/` | `implement-feature`, `add-tests`, `review-change`: plain Markdown procedures |
| `src/` | `Domain`, `Application`, `Infrastructure`, `Api` projects |
| `tests/` | Unit, integration and architecture tests |
| `docs/architecture.md` | Layers and the rules the tests enforce |
| `docs/DECISIONS.md` | Why things are the way they are |

## Using this repository with a coding agent

The agent context is tool-neutral. `AGENTS.md` holds the rules and
commands, and lists the procedures in `.agents/skills/`. Any agent that
reads `AGENTS.md` can follow them as ordinary files.

**Claude Code** reads `AGENTS.md` by itself from version 2.1.277, as
long as the repository has no `CLAUDE.md`. On an older version, create a
`CLAUDE.md` containing the single line `@AGENTS.md`.

Claude Code discovers skills only under `.claude/skills/`. The
procedures work without that, because `AGENTS.md` points to them. If you
also want them as invocable Claude Code skills, copy them into place
(`.claude/` is gitignored):

```bash
mkdir -p .claude && cp -R .agents/skills .claude/skills
```

## Stop and clean up

```bash
docker compose down        # keep the data
docker compose down -v     # delete the data
```

## License

MIT. See `LICENSE`.
