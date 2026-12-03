# Making the CI checks required

`.github/workflows/ci.yml` runs the checks. It does not block anything.
A pull request with a red check can still be merged unless the
repository says the checks are required. That is done with a ruleset
(or classic branch protection), which is repository configuration, not
a file in this repository.

Status: **verified on 2026-12-03** in this public repository. The sample
was developed in a private repository on GitHub's free plan, where
GitHub refused to create a ruleset: "Upgrade to GitHub Pro or make this
repository public to enable this feature." The ruleset described below
is now active on `main`, and "Confirm it works" records what happened.

## The two status checks

The workflow reports one status per job, named after the job:

- `Build and test`
- `Security checks`

A check can be selected as required only after it has run at least once
in the repository.

Two other workflows also report a status on pull requests: `Label`
(`.github/workflows/labeler.yml`) and `Assign`
(`.github/workflows/pr-assign-author.yml`). They are housekeeping, not
checks of the code. Do not make them required.

`README steps from an archive` (`.github/workflows/clean-room.yml`)
runs only on pull requests that change the README, the database setup,
the scripts or that workflow. Do not make it required either: a
required check that never starts leaves a pull request waiting.

## Create the ruleset

In the repository on GitHub: **Settings → Rules → Rulesets → New ruleset
→ New branch ruleset**.

1. Name it, and set **Enforcement status** to **Active**.
2. Under **Target branches**, add the default branch.
3. Enable **Require a pull request before merging**.
4. Enable **Require status checks to pass**, then add `Build and test`
   and `Security checks`.
5. Optionally enable **Require branches to be up to date before
   merging**, so the checks ran against the current `main`.
6. Keep the **Bypass list** empty, or administrators can merge past a
   failing check.

## Confirm it works

Open a pull request that applies `docs/evidence/boundary-violation.patch`.
`Build and test` should fail at the "Architecture tests" step and the
merge button should be blocked. Revert the patch on the branch; the
check turns green and the merge is allowed.

This was done on 2026-12-03, in pull request 1 of this repository.
`Build and test` failed at "Architecture tests", GitHub reported the
pull request as blocked, and `gh pr merge` was refused: "the base branch
policy prohibits the merge". After the patch was reversed, both jobs
passed and the merge was allowed. The pull request was closed without
merging. The output is in `docs/evidence/blocked-merge.txt`.

## Protect the checks themselves

A required check can still be rewritten by the pull request it judges.
For the `pull_request` event, GitHub runs the workflow from the pull
request's merge commit, so one change can edit a test, a script or the
workflow and still report success. `AGENTS.md` asks agents not to do
that. Nothing enforces it.

`.github/CODEOWNERS` names an owner for the workflow, the scripts, the
architecture tests, the build settings and `.editorconfig`. A pull
request that changes one of them asks that owner for a review. To make
the review mandatory, enable **Require review from Code Owners** in the
ruleset, under **Require a pull request before merging**.

Status: **not verified for this sample.** The ruleset on `main` does not
require code owner review, for the first reason below. Two things to
know before relying on it:

- GitHub does not let the author of a pull request approve it. With one
  maintainer, that maintainer's own changes to these paths cannot meet
  the requirement without a second owner or a bypass.
- GitHub reads `CODEOWNERS` from the base branch, so a pull request
  cannot remove its own review request.

## What this does not cover

- A ruleset guards merges into the target branch. It does not review the
  change. A person still approves the pull request.
- Checks only catch what they test. See "What is still only guidance" in
  `docs/validation-matrix.md`.
