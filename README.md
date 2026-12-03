# Work Items API: an agent-ready repository

A small ASP.NET Core Minimal API that tracks work items in PostgreSQL. It
is the sample for an article on preparing a repository for AI coding
agents: written context (`AGENTS.md`), reusable skills
(`.agents/skills/`), and tests that enforce the rules.

## Prerequisites

- .NET SDK 10.0.203 or a later 10.0 feature band (pinned in `global.json`)
- Docker, running (local database and integration tests)
- Git

Only for the security scripts: Bash, `jq`,
[gitleaks](https://github.com/gitleaks/gitleaks) (CI pins 8.30.1) and
access to nuget.org. Only for repeating the agent runs in
`docs/demonstration.md`: Claude Code.

The sample was developed on macOS, and CI runs it on Ubuntu 24.04.
Windows has not been tried. No cloud account is needed.

`NuGet.Config` names nuget.org as the source of vulnerability data.
`dotnet restore` and `dotnet build` fail with `NU1900` and `NU1905` when
they cannot get that data, for example offline. To build without the
audit, add `-p:NuGetAudit=false`.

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
| POST | `/work-items/{id}/complete` | 200 with the completed item | 404 if the ID is unknown |
| GET | `/work-items` | 200 with an array, oldest first | |
| GET | `/openapi/v1.json` | 200 OpenAPI document | |

Errors are `application/problem+json` (RFC 9457).

### Completing a work item

`POST /work-items/{id}/complete` takes no request body.

| Case | Response |
| --- | --- |
| Open item | `200 OK` with the item; `status` is `Completed` and `completedAtUtc` is the UTC time of completion |
| Already completed | `200 OK` with the item unchanged; the original `completedAtUtc` is kept, so a retry is safe |
| Unknown ID | `404` problem response, same shape as `GET /work-items/{id}` |
| ID is not a GUID | `404` |

```bash
curl -i -X POST http://localhost:5080/work-items/01a1cc37-e433-7ac0-b3bc-f8eda28a3f50/complete
```

```http
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8

{"id":"01a1cc37-e433-7ac0-b3bc-f8eda28a3f50","title":"Review the completion endpoint","status":"Completed","createdAtUtc":"2026-11-11T20:06:17.395585+00:00","completedAtUtc":"2026-11-11T20:06:17.697315+00:00"}
```

The reasoning behind these choices is in `docs/DECISIONS.md` (D11).

**Known limit.** Completion is not guarded against concurrent requests.
If two requests complete the same open item at the same instant, both
can return 200 with different timestamps, and the later one is stored.
Retries sent one after another are safe. A production API would add an
optimistic concurrency token (for example PostgreSQL's `xmin` row
version) and return the stored item when the save loses the race. See
`docs/DECISIONS.md` (D17).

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

The second exits with code 1 when it finds a vulnerable package and with
code 2 when it cannot tell: no report, a report in an unexpected format,
a report that lists problems, or one that did not consult nuget.org. An
empty report from a source with no vulnerability data proves nothing.
The script has its own tests, which need only Bash and `jq`:

```bash
./scripts/test-check-vulnerabilities.sh
```

The first scans git history. In a folder that has none, such as a ZIP
of these files, it exits with code 2 and says there is nothing to scan.
Clone the repository to run it.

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

## Commit messages

Commits follow [Conventional Commits 1.0.0](https://www.conventionalcommits.org/en/v1.0.0/).
To get the template with the types and scopes in your editor:

```bash
git config commit.template .gitmessage
```

## Using this repository with a coding agent

The agent context is tool-neutral. `AGENTS.md` holds the rules and
commands, and lists the procedures in `.agents/skills/`. Any agent that
reads `AGENTS.md` can follow them as ordinary files.

**Claude Code** reads `AGENTS.md` by itself from version 2.1.277, with
its default settings, as long as there is no `CLAUDE.md` in the working
directory or above it. To check, run `/memory` in a session and look for
the path of `AGENTS.md` in the list. On an older version, create a
`CLAUDE.md` containing the single line `@AGENTS.md`.

Claude Code discovers skills only under `.claude/skills/`. The
procedures work without that, because `AGENTS.md` points to them. If you
also want them as invocable Claude Code skills, copy them into place
(`.claude/` is gitignored):

```bash
mkdir -p .claude && cp -R .agents/skills .claude/skills
```

`docs/demonstration.md` records two real agent runs of one feature
request. The tags `run-1-start` and `run-2-start` mark the commits they
started from, and that file ends with the command to repeat one. The
tags are in the git repository only; a ZIP of the files does not have
them.

## Stop and clean up

```bash
docker compose down        # keep the data
docker compose down -v     # delete the data
```

## License

MIT. See `LICENSE`.
