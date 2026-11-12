# Decisions

Each entry: what was chosen, why, and what would change it.
Dates are when the decision was recorded.

## D1. Brief defaults adopted (2026-11-11)

C# on .NET 10 (SDK 10.0.203 pinned in `global.json`), ASP.NET Core
Minimal API, PostgreSQL 17 through EF Core, four `src` projects, xUnit,
Testcontainers. No deviation from the brief's table except D5 and D6.

## D2. License: MIT (2026-11-11)

Approved by the author on 2026-11-11. `LICENSE` names Jimmy Kurian, 2026.

## D3. Commit identity and signing (2026-11-11)

Author instruction: commits use the GitHub noreply address of the
personal `jimmykurian` account and are GPG-signed, so history shows no
personal or employer email and reads as Verified if the repository is
made public. Set in repository-local git config only. The repository is
local; nothing has been pushed.

## D4. No database password in the repository (2026-11-11)

`docker-compose.yml` reads `POSTGRES_PASSWORD` from a gitignored `.env`;
`.env.example` holds a placeholder. The API reads
`ConnectionStrings:WorkItems` from .NET user-secrets or an environment
variable and fails at startup with a pointer to the README if it is
missing. Cost: two setup steps for the reader. Benefit: the "no secrets
in the repo" rule has no exception to explain, and a secret scan of
tracked files is clean.

Migrations are applied with `dotnet ef database update`, not at startup,
so schema changes are an explicit step.

## D5. Test projects seeded in Phase 1 (2026-11-11)

The brief schedules tests for Phase 2. All three test projects exist now
with a first set of tests (20 in total). Reason: `AGENTS.md` and the
skills must contain commands that really run, and this showed early that
Testcontainers and the architecture library work on .NET 10. Phase 2
still owns full coverage, the endpoint-to-Infrastructure rule, CI and the
recorded fail-then-fix cycle.

## D6. xUnit v3 on Microsoft.Testing.Platform (2026-11-11)

`xunit.v3` 4.0.2 runs on Microsoft.Testing.Platform. The .NET 10 SDK
refuses to run it through the older VSTest path, so `global.json` sets
`"test": { "runner": "Microsoft.Testing.Platform" }`. Consequences:
`Microsoft.NET.Test.Sdk` and `xunit.runner.visualstudio` are not
referenced, and one project is selected with
`dotnet test --project <path>`.

## D7. Architecture tests use ArchUnitNET (2026-11-11)

`TngTech.ArchUnitNET.xUnitV3` 0.13.5. It was first built with
NetArchTest 1.3.2 (see D10), then switched once ArchUnitNET could be
restored. Both were probed with a rule expected to fail, and both
reported the offending types. ArchUnitNET is kept: it is actively
maintained and its failure message names each type and the dependency
it has.

## D8. Timestamps: UTC, microsecond precision (2026-11-11)

`UtcTimestamp.From` converts to UTC and truncates to microseconds in the
domain. PostgreSQL `timestamptz` stores microseconds, while .NET carries
100-nanosecond ticks. Without truncation the value returned by `POST`
differs from the value later returned by `GET`. The integration test
`Created_item_can_be_read_back_unchanged` covers this.

## D9. Unreadable request bodies return 400 everywhere (2026-11-11)

Found during verification: malformed JSON returned 500 in the
Development environment, because Minimal APIs throw on bad requests
there by default. `RouteHandlerOptions.ThrowOnBadRequest` is now `false`
so the response is a 400 problem response in every environment. Covered
by `Create_with_malformed_json_returns_400`.

## D10. Package versions came from a restricted machine (2026-11-11)

The build machine cannot reach nuget.org. Author decision: restore from
the local NuGet cache, offline. Later the author allowed ArchUnitNET
alone to be restored through the machine's configured feed, for local
use. No feed configuration is committed; there is no `nuget.config`, so
readers restore from nuget.org.

Effects to revisit on a machine with nuget.org access:

- Versions in `Directory.Packages.props` are the newest that were in the
  cache, not necessarily the newest published.
- `dotnet-ef` is 10.0.2 while EF Core is 10.0.14. The tool works and
  prints a version warning. Align them.
- A restore from nuget.org has **not** been tested.
- NuGet vulnerability auditing needs an online source; it has not run.

## D11. Completion endpoint semantics (approved 2026-11-11)

The brief requires this decision in writing before the feature is coded.
The author approved the following for
`POST /work-items/{id}/complete`:

| Case | Response |
| --- | --- |
| Open item | `200 OK` with the updated item; `status` is `Completed`, `completedAtUtc` is set from `TimeProvider` |
| Already completed | `200 OK` with the item unchanged; the original `completedAtUtc` is kept (idempotent) |
| Unknown ID | `404` problem response, same shape as `GET /work-items/{id}` |
| ID is not a GUID | `404` from routing, same as `GET` today |

Why idempotent `200` over `409 Conflict`: a client that retries after a
timeout gets the same answer and the same timestamp, and "complete" has
one end state. The alternative, `409` on repeat, tells the caller more
but makes retries an error path.

The request has no body. The domain method takes the current time as a
parameter and is the only place the status changes.

Approved by the author on 2026-11-11, before any implementation.

## D12. Private GitHub repository for CI (2026-11-11)

Author decision: create `jimmykurian/agent-ready-repositories` as a
private repository on the personal account, to get real GitHub Actions
runs. It stays private until the author decides otherwise.

This closes two items from D10: a restore from nuget.org works (CI run
43092235771), and the NuGet audit has run with an online source.
Still open from D10: `dotnet-ef` 10.0.2 against EF Core 10.0.14, and
package versions that are only the newest in the local cache.

## D13. Required checks are documented, not demonstrated (2026-11-11)

GitHub does not allow rulesets on a private repository under the
account's current plan. The ruleset is therefore described in
`docs/required-checks.md` and marked not verified. Author decision (2026-11-11): document only. The repository stays
private, the article shows the real failing checks and explains how to
make them required, and it does not show or claim a blocked merge.

## D14. Two layers for vulnerable packages (2026-11-11)

Layer 1: `NuGetAudit` with warnings as errors fails `dotnet restore`
(seen in CI as `NU1903`). Layer 2: `scripts/check-vulnerabilities.sh`
reads the JSON report and exits 1 (seen in CI with restore auditing
turned off). Layer 2 exists because the report command prints findings
without failing, and because Layer 1 can be switched off in one line of
a props file. The script also exits 2 when no online source was
consulted, after it was seen to report "No vulnerable packages found"
offline.

## D15. Demonstration run by a separate headless session (2026-11-11)

Author decision. The completion feature was implemented by a new
`claude -p` session given only the feature request, so the record shows
what the repository's own context achieves. Its commit is kept
unmodified; corrections are separate commits. See
`docs/demonstration.md`.

## D16. Conventional Commits, and history rewritten once (2026-11-11)

Author instruction: commit messages follow Conventional Commits 1.0.0,
with a `.gitmessage` template listing this repository's types and
scopes. Every existing commit was rebuilt with a conforming message.

In the same rewrite the private project brief was removed from every
commit (author decision). It names the editor and the editorial
timeline, and does not belong in a repository that may become public.
It is now a local, gitignored file.

What the rewrite kept: file contents (apart from the brief), author,
dates, and GPG signatures (each commit was re-signed). What it changed:
every commit hash, and the `baseline-v1` tag, which now points at the
rewritten baseline commit. GitHub Actions runs made before the rewrite
ran on the old hashes; the table in `docs/PROGRESS.md` maps old to new.

## D17. Concurrent completion is a stated limit, not fixed (2026-11-11)

`WorkItemService.CompleteAsync` reads the item, checks it is open, then
saves. Two simultaneous first completions of the same item can both
pass the check; both return 200 and the later timestamp is stored.
Sequential retries are unaffected. The headless agent reported this in
its own summary; no test covers it.

Author decision: state it as a known limit in `README.md` and the
article, and do not fix it in the sample. Reasons: the fix (an `xmin`
concurrency token, a second migration, reload logic and a race test)
adds an EF Core topic the article is not about; a race test is hard to
make deterministic, and a flaky check would undercut the point that
checks are the verification boundary; and the gap is a real example of
something tests and CI did not catch and a person had to judge.

## D18. Tool-neutral agent context (2026-11-11)

Author decision. The repository no longer has a `CLAUDE.md` or a
`.claude/` folder:

- `AGENTS.md` is the single context file.
- Skills live in `.agents/skills/<name>/SKILL.md` as plain Markdown, and
  `AGENTS.md` lists each with its trigger and path.
- No symlink from `.claude/skills`. `.claude/` is gitignored.

What this rests on, each checked on 2026-11-11:

- Anthropic's Claude Code memory documentation says `AGENTS.md` is read
  without a `CLAUDE.md`, an import or a setting, from version 2.1.277,
  and only when no `CLAUDE.md` exists in the working directory or above.
- Tested on Claude Code 2.1.322 in throwaway folders: with only
  `AGENTS.md`, its content was loaded; with both files, only `CLAUDE.md`
  was. So the old `CLAUDE.md` had been shadowing `AGENTS.md`, and the
  first demonstration reached `AGENTS.md` only because `CLAUDE.md` told
  the agent to read it.
- Same test for skills: found under `.claude/skills/`; not found under
  `.agents/skills/`, `.skills/` or `skills/`; found through a symlink
  from `.claude/skills`.

Why no symlink: the same documentation warns that Windows clones may
check a symlink out as a plain text file, and a ZIP may flatten it. The
cost is that Claude Code does not auto-discover the skills; an agent
finds them through `AGENTS.md`. `README.md` gives a one-line copy for
readers who want them as invocable Claude Code skills.

`.agents/` is a naming choice. No tool tested here discovers skills
there.

One rule was added to `AGENTS.md` in the same change, from the first
demonstration's finding: do not write sample output that was not
observed. The second demonstration run therefore differs from the first
in two ways, the layout and this rule.
