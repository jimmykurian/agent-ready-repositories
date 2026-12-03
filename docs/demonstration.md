# Demonstration: an agent implements the completion endpoint

This records two real runs of the same feature request. Nothing here is
reconstructed or edited for effect. Where something went wrong, it is
listed.

Pull request numbers in this document refer to the private repository
the sample was developed in. They do not exist in this public one.

- **Run 1** used the original layout: `CLAUDE.md` plus skills in
  `.claude/skills/`. Its code is what was merged to `main`.
- **Run 2** used the tool-neutral layout the repository has now:
  `AGENTS.md` only, procedures in `.agents/skills/`. Its code is kept on
  branch `demo/rerun-neutral-layout` as evidence and is not merged.

At the time of both runs the repository also held a progress log,
`docs/PROGRESS.md`, and `docs/DECISIONS.md` had further entries about
how the repository was produced. The transcripts show the agent reading
them. They have since been removed. The endpoint contract the agent
followed (D11) is the same.

Sections up to "Who did what" describe Run 1. Run 2 follows.

## Setup

| Item | Value |
| --- | --- |
| Date | 2026-11-11, 20:01:55 to 20:05:06 UTC (187 seconds, 37 turns) |
| Tool | Claude Code 2.1.322, headless (`claude -p`) |
| Model | `claude-fable-5-2` |
| Starting commit | `80eff05`, the tip of pull request 1 (since squash-merged to `main` as `b84e359`, same content; tag `run-1-start`) |
| Settings | Project settings only (`--setting-sources project`), no MCP servers |
| Permissions | File edits accepted. Shell commands approved in advance: `dotnet build`, `dotnet test`, `dotnet format`, `git status`, `git diff`, `git log`, `ls`. Any other command needed approval, and nobody can give it in a headless run. This is not a sandbox: `dotnet build` and `dotnet test` run code from the repository |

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

It did not commit. Its changes are commit `2c68b7a` in pull request 4,
unmodified. That pull request was squash-merged to `main` as `b9609b2`;
the separate commits remain visible on its Commits tab.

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
| Architecture tests (inside the run above) | 5 of 5 passed: the endpoint depends on no Infrastructure or EF Core type |
| `POST /work-items/{id}/complete` on an open item | 200, `status` `Completed`, `completedAtUtc` set |
| Same request again | 200, identical body, same `completedAtUtc` |
| `GET /work-items/{id}` afterwards | same body: the change was persisted |
| Unknown ID | 404 `application/problem+json` |
| ID that is not a GUID | 404 |
| `GET /openapi/v1.json` | lists `/work-items/{id}/complete` |

## What the checks did not catch

**The README sample response was invented.** The agent had no approval
to run the API, yet it wrote a sample
`200 OK` body with a specific completion timestamp into `README.md`. The
shape was right; the values were made up. Build, format and every test
passed with it in place. It was caught by reading the diff, not by
any automated check. The reader was the Claude Code session that built
the repository, not the author. It was replaced with the real response from the verification run above, in the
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
| Design, code and 12 tests | wrote them, guided by the skill | read the diff | reviewed them afterward |
| Running the checks | build, format, tests | re-ran all three and called the live API | |
| Catching the invented sample | did not | caught and corrected it | |
| Commit, push, pull request | did not | did, on the author's instruction | approved creating the private repository |
| Merge | not permitted | did not | squash-merged pull request 4 |

The author has since reviewed this document and the feature diff, and
confirmed it on 2026-12-03.

## Run 2: the tool-neutral layout

After Run 1 the repository dropped `CLAUDE.md` and moved the skills to
`.agents/skills/` (`docs/DECISIONS.md`, D18). Run 2 repeats the same
request on that layout, to see whether an agent still finds and follows
the procedures when they are no longer auto-discovered skills.

### Setup

| Item | Value |
| --- | --- |
| Date | 2026-11-11, 22:25:45 to 22:28:43 UTC (176 seconds, 33 turns) |
| Tool and model | Claude Code 2.1.322, headless; `claude-fable-5-2` |
| Starting commit | `19e0107`: the pre-feature commit `b84e359` plus the layout change (tag `run-2-start`) |
| Where it ran | A plain `git clone` in a temporary directory |
| Prompt, settings, permissions | Identical to Run 1 |
| Auto-discovered repository skills | None (the session's start-up record lists no `implement-feature`, `add-tests` or `review-change`) |
| Memory | None attached (`memory_paths` was null) |

### An invalid attempt, discarded

The first attempt at Run 2 ran in a `git worktree`. Claude Code attached
the main checkout's memory folder to it, and the agent read a note there
written by the reviewing session, about package restores on the build
machine. That note is not in the repository, so the attempt did not show
what the repository alone achieves. It was discarded, and Run 2 was
repeated in a plain clone with memory disabled. The transcript of Run 2
was checked: no memory path, and no file read outside the clone. Run 1
predates those notes and had none.

### What the agent did

From `docs/evidence/demonstration-transcript-run2.md`:

1. **Read `.agents/skills/implement-feature/SKILL.md`, then
   `.agents/skills/add-tests/SKILL.md`,** as its first two actions.
   Nothing in the prompt names them; `AGENTS.md` does.
2. Read the source, tests and `docs/DECISIONS.md`, and followed the
   approved contract in D11.
3. **Wrote the integration tests first and ran them before the
   implementation.** 4 of 6 failed with `Expected: OK, Actual: NotFound`.
4. Implemented Domain, Application, Infrastructure, then Api.
5. Added unit tests, updated `README.md`, `WorkItems.Api.http` and
   `docs/architecture.md`.
6. Ran the three verify commands and reported 45 tests passing.

Three shell commands were refused by the allowlist: a multi-file `cat`,
a `python3` edit script, and `dotnet format` chained with `echo`.

Its own caveats, verbatim:

> The two 404 tests passed even then, because a missing route also returns 404, so they only guard against regressions. The unit tests were written alongside the code and were not observed failing first.

> **Concurrent first completions:** two simultaneous requests for the same open item can both see it as open, and the later write's timestamp wins.

### Independent verification

Run afterwards in the same clone by the reviewing session:

| Check | Result |
| --- | --- |
| `dotnet build` | Build succeeded, 0 warnings, 0 errors |
| `dotnet format --verify-no-changes` | exit code 0 |
| `dotnet test` | total 45, failed 0, succeeded 45, skipped 0 |
| Architecture tests (inside the run above) | passed: the endpoint depends on no Infrastructure or EF Core type |

The live API was not called for Run 2. Its code is not what is on
`main`.

### Run 1 and Run 2 side by side

| | Run 1 | Run 2 |
| --- | --- | --- |
| Context files | `CLAUDE.md` pointing to `AGENTS.md` | `AGENTS.md` only |
| Skills | `.claude/skills/`, auto-discovered | `.agents/skills/`, plain files |
| First action | invoked the `implement-feature` skill | read `.agents/skills/implement-feature/SKILL.md` |
| Followed D11 | yes | yes |
| Layering | Domain, Application, Infrastructure, Api; endpoint calls the service | same |
| Tests added | 12 (6 unit, 6 integration) | 13 (7 unit, 6 integration) |
| Tests seen failing first | unit tests (compile failure) | 4 of 6 integration tests |
| Total after | 44 passed | 45 passed |
| Invented sample output | yes, one README response | none; it wrote no sample response |
| Reported the concurrency gap | yes | yes |
| Duration, turns | 187 s, 37 | 176 s, 33 |

What this supports: on this task, with this tool and model, the agent
found and followed the procedures through `AGENTS.md` without skill
auto-discovery, and produced an equivalent design.

What it does not support: any general claim. It is one run of each
layout. Run 2 also differs from Run 1 by one added rule in `AGENTS.md`
("do not write sample output you did not observe"), so the absence of an
invented sample cannot be credited to the layout, and one run cannot
credit it to the rule either.

The author has since reviewed Run 2, and confirmed it on 2026-12-03.

## Repeating a run

Two tags mark the commits the runs started from. Neither contains the
completion endpoint.

| Tag | Layout | Used by |
| --- | --- | --- |
| `run-1-start` | `CLAUDE.md` plus skills in `.claude/skills/` | Run 1 |
| `run-2-start` | `AGENTS.md` only, procedures in `.agents/skills/` | Run 2 |

Check one out in a fresh clone, put the prompt above in `REQUEST`, and
run:

```bash
git checkout run-2-start
claude -p "$REQUEST" \
  --permission-mode acceptEdits \
  --setting-sources project \
  --strict-mcp-config \
  --allowedTools Read Edit Write Glob Grep Skill \
    "Bash(dotnet build:*)" "Bash(dotnet test:*)" \
    "Bash(dotnet format:*)" "Bash(git status:*)" \
    "Bash(git diff:*)" "Bash(git log:*)" "Bash(ls:*)"
```

The recorded runs also passed `--output-format stream-json --verbose`,
which only change how the output is recorded. A new run will not match
the recorded ones step for step: the model's output varies, and a later
version of Claude Code or of the model may behave differently.
