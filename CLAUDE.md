# CLAUDE.md

Read `AGENTS.md` first. It holds the architecture rules, commands and
definition of done for this repository, and applies to every agent.

Claude Code specifics:

- Skills are in `.claude/skills/`. Use `implement-feature` for behavior
  changes, `add-tests` for new tests, and `review-change` before a commit
  or pull request.
- Before reporting a change as done, run the three "Verify" commands in
  `AGENTS.md` and quote their real results.
- Integration tests need Docker running. If it is not, say so; do not
  report those tests as passed.
