#!/usr/bin/env bash
# Scans the full git history for secrets with gitleaks.
# Exit code 0: nothing found. Exit code 1: at least one finding.
# Exit code 2: there was no history to scan.
set -euo pipefail

# gitleaks reports "no leaks found" when it scans zero commits, so a
# folder without git history (the ZIP download, for example) would pass
# without anything having been checked.
if ! git rev-parse --is-inside-work-tree > /dev/null 2>&1; then
  echo "This folder is not a git repository; there is no history to scan." >&2
  exit 2
fi
if ! git rev-parse --verify --quiet HEAD > /dev/null; then
  echo "This repository has no commits; there is no history to scan." >&2
  exit 2
fi

gitleaks git . --no-banner --redact --exit-code 1
