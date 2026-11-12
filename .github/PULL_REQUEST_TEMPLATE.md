# Description

Summarize the change and why it's needed. Link the related issue, if any.

Fixes # (issue)

## Type of change

Delete the options that don't apply.

- [ ] Bug fix: an endpoint, rule or check that behaves wrongly
- [ ] New behavior: an endpoint or business rule
- [ ] Contract change: a route, status code or response shape (title marked
      with `!`, `README.md` "Endpoints" updated, and a `docs/DECISIONS.md`
      entry when it changes a decision)
- [ ] Guardrail change: an architecture rule, analyzer setting, CI check or
      script
- [ ] Agent context change: `AGENTS.md` or a skill
- [ ] Build, CI or tooling change
- [ ] Documentation only

## How Has This Been Tested?

Tick only what you ran. Integration tests need Docker.

- [ ] `dotnet build` passes with 0 warnings
- [ ] `dotnet format --verify-no-changes` exits 0
- [ ] `dotnet test` passes (unit, architecture, integration)
- [ ] `./scripts/check-secrets.sh` exits 0
- [ ] A rule change has a unit test in `tests/WorkItems.UnitTests`
- [ ] An endpoint change has a test for each status code in
      `tests/WorkItems.IntegrationTests`

## Checklist

- [ ] The PR title follows Conventional Commits, with a scope from
      `.gitmessage` where one fits
- [ ] Commits are signed (Verified)
- [ ] No secrets, connection strings, package feed URLs, or employer or
      customer material
- [ ] No check was weakened, skipped or deleted to make this pass
- [ ] Existing migrations are unchanged; a model change adds a new migration
- [ ] New third-party actions are pinned to a full commit SHA with a version
      comment
- [ ] `README.md`, `AGENTS.md` and `docs/` are updated if a command, rule or
      decision changed
- [ ] Sample output in docs was copied from a real run

## Output

Paste the real command output or HTTP response before and after the change,
or mark as N/A. Do not write output you did not observe.
