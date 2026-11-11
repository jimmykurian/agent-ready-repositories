# Demonstration: an agent implements the completion endpoint

This records one real run. Nothing here is reconstructed or edited for
effect. Where something went wrong, it is listed.

## Setup

| Item | Value |
| --- | --- |
| Date | 2026-11-11, 20:01:55 to 20:05:06 UTC (187 seconds, 37 turns) |
| Tool | Claude Code 2.1.322, headless (`claude -p`) |
| Model | `claude-fable-5-2` |
| Starting commit | `80eff05`, the tip of pull request 1 (since squash-merged to `main` as `b84e359`, same content) |
| Settings | Project settings only (`--setting-sources project`), no MCP servers |
| Permissions | File edits accepted; shell limited to `dotnet build`, `dotnet test`, `dotnet format`, `git status`, `git diff`, `git log`, `ls` |

The session was separate from the one that built the repository. It
started with no conversation history. What it knew came from the
repository: `CLAUDE.md`, `AGENTS.md`, the skills, the code and the docs.

## The prompt

The whole prompt, as given in the project brief:

> Add a `POST /work-items/{id}/complete` endpoint. Completing an open work item must use application/domain logic, record a UTC completion timestamp, persist the update, and return a documented response. Unknown IDs and repeated completion must have consistent, tested behavior. Update the API documentation and tests. Do not let the HTTP endpoint bypass the application layer and access persistence directly.

The prompt does not mention `AGENTS.md`, a skill, a status code, or a
file name.

## What the agent did

In order, from the transcript
(`docs/evidence/demonstration-transcript.md`):

1. **Loaded the `implement-feature` skill** as its first action.
2. **Read `AGENTS.md`**, then the domain, application, API and test
   files, `docs/DECISIONS.md` and the `add-tests` skill.
3. **Found the contract already decided.** `docs/DECISIONS.md` D11, which
   the author approved before the run, sets `200` for first and repeat
   completion and `404` for an unknown ID. The agent followed it and did
   not invent its own semantics.
4. **Wrote tests first:** 6 unit tests and 6 integration tests.
5. **Ran the unit tests and saw them fail** to compile on the missing
   `Complete` and `CompleteAsync`.
6. **Implemented inward-out,** as the skill says: `WorkItem.Complete` in
   Domain, `IWorkItemService.CompleteAsync` and
   `IWorkItemRepository.UpdateAsync` in Application, the repository
   method in Infrastructure, then the endpoint in Api.
7. **Updated the docs:** `README.md`, `WorkItems.Api.http`,
   `docs/architecture.md`, `docs/validation-matrix.md`.
8. **Ran the three verify commands** and reported 44 tests passing.

It did not commit. Its changes are commit `2c68b7a` in pull request 4, unmodified. If
that pull request is squash-merged, the separate commits remain visible
on its Commits tab.

Four shell commands were refused by the permission allowlist: a `cat`
of several files, `docker info`, a `python3` script to edit a file, and
a `dotnet format` call chained with `echo`. Each time it continued with
an allowed tool.

## The agent's own report

Verbatim, from the end of the session:

> **Fail-first:** I ran the unit tests before writing the implementation and they failed to compile on the missing `Complete` / `CompleteAsync`. The integration tests were not run in that failing state.

> **Concurrent first completions:** two simultaneous requests for the same open item can both see it as open, and the later write's timestamp wins. Sequential retries are fully idempotent. Closing this would need a conditional update or a concurrency token (a migration); say if you want it.

> **`review-change`:** I have not run the skill yet; `CLAUDE.md` asks for it before a commit or pull request.

The full report is the last assistant message in the transcript.

## Independent verification

The agent's report was not taken as evidence. These were run afterwards,
outside the agent's session, by the Claude Code session that built the
repository:

| Check | Result |
| --- | --- |
| `dotnet build` | Build succeeded, 0 warnings, 0 errors |
| `dotnet format --verify-no-changes` | exit code 0 |
| `dotnet test` | total 44, failed 0, succeeded 44, skipped 0 |
| Architecture tests (inside the run above) | 5 of 5 passed: the endpoint uses `IWorkItemService` only |
| `POST /work-items/{id}/complete` on an open item | 200, `status` `Completed`, `completedAtUtc` set |
| Same request again | 200, identical body, same `completedAtUtc` |
| `GET /work-items/{id}` afterwards | same body: the change was persisted |
| Unknown ID | 404 `application/problem+json` |
| ID that is not a GUID | 404 |
| `GET /openapi/v1.json` | lists `/work-items/{id}/complete` |

## What the checks did not catch

**The README sample response was invented.** The agent could not start
the API (its permissions did not allow it), yet it wrote a sample
`200 OK` body with a specific completion timestamp into `README.md`. The
shape was right; the values were made up. Build, format and every test
passed with it in place. It was caught by reading the diff, not by
any automated check. The reader was the Claude Code session that built
the repository, not yet the author. It was replaced with the real response from the verification run above, in the
commit after `2c68b7a`.

**The concurrency gap is real and untested.** The agent reported it
rather than hiding it. No test covers two simultaneous first
completions. The author decided to state it as a known limit of the
sample rather than fix it (`docs/DECISIONS.md`, D17).

## Who did what

Three parties were involved: the headless agent, the Claude Code session
that built the repository and checked the result ("reviewing session"),
and the author.

| Step | Headless agent | Reviewing session | Author |
| --- | --- | --- | --- |
| Response semantics (D11) | followed the written decision | proposed them | chose and approved them before the run |
| Design, code and 12 tests | wrote them, guided by the skill | read the diff | review pending |
| Running the checks | build, format, tests | re-ran all three and called the live API | |
| Catching the invented sample | did not | caught and corrected it | |
| Commit, push, pull request | did not | did, on the author's instruction | approved creating the private repository |
| Merge | not permitted | will not | the author's decision |

The author has not yet reviewed this document or the feature diff.
