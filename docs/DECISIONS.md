# Decisions

Design choices for the sample, each with what was chosen, why, and what
would change it. Dates are when the decision was recorded.

Numbers are stable identifiers, cited from other files and from the
recorded agent transcripts. They are not consecutive: entries about how
the repository was produced, rather than how the sample is designed, are
not kept here.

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

## D6. xUnit v3 on Microsoft.Testing.Platform (2026-11-11)

`xunit.v3` 4.0.2 runs on Microsoft.Testing.Platform. The .NET 10 SDK
refuses to run it through the older VSTest path, so `global.json` sets
`"test": { "runner": "Microsoft.Testing.Platform" }`. Consequences:
`Microsoft.NET.Test.Sdk` and `xunit.runner.visualstudio` are not
referenced, and one project is selected with
`dotnet test --project <path>`.

## D7. Architecture tests use ArchUnitNET (2026-11-11)

`TngTech.ArchUnitNET.xUnitV3` 0.13.5. The rules were first written with
NetArchTest 1.3.2, then moved to ArchUnitNET. Both were probed with a
rule expected to fail, and both reported the offending types.
ArchUnitNET is kept: it is actively maintained and its failure message
names each type and the dependency it has.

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

## D10. Package versions are pinned, not necessarily the newest (2026-11-11)

`Directory.Packages.props` pins the exact versions this sample was built
and tested with. They were not checked against the newest published
versions.

`dotnet-ef` is 10.0.2 while EF Core is 10.0.14. The tool works and
prints a version warning. Aligning them is open.

## D11. Completion endpoint semantics (approved 2026-11-11)

This was decided in writing before the feature was coded. The author
approved the following for `POST /work-items/{id}/complete`:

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

## D14. Two layers for vulnerable packages (2026-11-11)

Layer 1: `NuGetAudit` with warnings as errors fails `dotnet restore`
(seen in CI as `NU1903`). Layer 2: `scripts/check-vulnerabilities.sh`
reads the JSON report and exits 1 (seen in CI with restore auditing
turned off). Layer 2 exists because the report command prints findings
without failing, and because Layer 1 can be switched off in one line of
a props file. The script also exits 2 when no online source was
consulted, after it was seen to report "No vulnerable packages found"
offline.

Changed 2026-12-02: the guard now requires nuget.org by name. An HTTPS
feed can also lack vulnerability data, and the report gives no sign of
it.

Changed again 2026-12-02: `NuGet.Config` names nuget.org under
`auditSources`. Restore now fails when that source returns no
vulnerability data (`NU1905`) or cannot be reached (`NU1900`), both seen
locally. The cost is that restore and build fail on a machine that
cannot reach nuget.org unless the audit is switched off with
`-p:NuGetAudit=false`. The file sets no package source. The script also
checks the report before trusting it: a failed command, text that is not
JSON, missing fields, an unknown report version and listed problems all
exit 2. `scripts/test-check-vulnerabilities.sh` runs those cases against
saved reports, in CI as well.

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

## D19. Code owners for the checks; one rule left to review (2026-12-02)

`.github/CODEOWNERS` names an owner for the workflow, the scripts, the
architecture tests, the build settings and `.editorconfig`. A change can
otherwise edit the checks that judge it, and only `AGENTS.md` says not
to. Making the owner's review mandatory is a ruleset option. It is not
switched on: GitHub does not let a pull request's author approve it, and
this repository has one maintainer. That part is therefore not verified
(`docs/required-checks.md`).

Rule 2 in `AGENTS.md` says endpoints never use a repository. The
architecture tests cover Infrastructure and EF Core types, and
`IWorkItemRepository` is an Application type, so an endpoint that takes
it as a parameter fails nothing. A sixth test could forbid that. It was
not added, so that the recorded test counts and CI evidence stay as they
were observed. The gap is listed under "What is still only guidance" in
`docs/validation-matrix.md`.

## D20. The download is a copy without git history (2026-12-03)

The ZIP that accompanies the article is an archive of `main`: tracked
files only, no `.git` folder. That keeps build output, local settings
and everything untracked out of it by construction.

Two things need the history and so need a clone: the secret scan, and
the tags `run-1-start` and `run-2-start`. The scan used to pass in such
a folder, because gitleaks reports "no leaks found" after scanning zero
commits. `scripts/check-secrets.sh` now exits 2 there.

`.github/workflows/clean-room.yml` unpacks an archive of the commit into
an empty folder and follows the README from the top: build, database,
migration, every endpoint, tests, format check and the scripts. It runs
by hand and on pull requests that change the README, the database setup,
the scripts or the workflow itself.

