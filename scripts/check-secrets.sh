#!/usr/bin/env bash
# Scans the full git history for secrets with gitleaks.
# Exit code 0: nothing found. Exit code 1: at least one finding.
set -euo pipefail

gitleaks git . --no-banner --redact --exit-code 1
