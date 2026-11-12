# Making the CI checks required

`.github/workflows/ci.yml` runs the checks. It does not block anything.
A pull request with a red check can still be merged unless the
repository says the checks are required. That is done with a ruleset
(or classic branch protection), which is repository configuration, not
a file in this repository.

Status: **not verified for this sample.** On 2026-11-11 GitHub refused
to create the ruleset on the private repository: "Upgrade to GitHub Pro
or make this repository public to enable this feature." The steps below
follow GitHub's documentation and have not been exercised here. Without
a ruleset, the failing demo pull requests could have been merged.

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

## What this does not cover

- A ruleset guards merges into the target branch. It does not review the
  change. A person still approves the pull request.
- Checks only catch what they test. See "What is still only guidance" in
  `docs/validation-matrix.md`.
