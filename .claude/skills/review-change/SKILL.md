---
name: review-change
description: Review a diff in the Work Items API against the repository's architecture rules and verification commands. Use before committing, before opening a pull request, or when asked to review a change or branch.
---

# Review a change

Report findings. Do not fix them unless asked.

## Steps

1. **See the change.**

   ```bash
   git status --short
   git diff main...HEAD --stat
   git diff main...HEAD
   ```

   For uncommitted work, use `git diff` and `git diff --staged`.
2. **Run the checks** and record each result:

   ```bash
   dotnet build
   dotnet format --verify-no-changes
   dotnet test
   ```

3. **Check the rules in `AGENTS.md`.** For each changed file ask:
   - Does an endpoint touch `WorkItemsDbContext`, a repository, or any
     `WorkItems.Infrastructure` type? (Only `Program.cs` may.)
   - Is a business rule written outside `WorkItems.Domain`?
   - Does Domain or Application reference EF Core or Npgsql?
   - Is the clock read directly instead of through `TimeProvider`?
   - Was an existing migration edited rather than a new one added?
4. **Check the tests.** Every new status code or rule has a test. No test
   was deleted, skipped or weakened. No guardrail file listed under
   "Do not change without asking" was modified.
5. **Check the commit messages.** Each follows Conventional Commits as
   described in `AGENTS.md` and `.gitmessage`.

   ```bash
   git log main..HEAD --format=%s
   ```

6. **Check for secrets.** No passwords, tokens or connection strings in
   the diff.

   ```bash
   git diff main...HEAD | grep -n -i -E "password=|secret|token"
   ```

7. **Check the docs.** `README.md` and
   `src/WorkItems.Api/WorkItems.Api.http` match the behavior.

## Report format

- **Checks:** build, format, test, each as pass or fail with the summary
  line.
- **Blocking:** rule violations and failing checks, with `file:line`.
- **Non-blocking:** suggestions.
- **Not verified:** anything you could not run, and why.

## Done when

All three checks were run in this session, and every blocking finding
names a file and line. A human still approves the change; this review
does not replace that.
