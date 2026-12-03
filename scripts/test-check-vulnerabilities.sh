#!/usr/bin/env bash
# Tests scripts/check-vulnerabilities.sh against saved reports and checks
# the exit code of each. The reports are hand-written fixtures; see
# scripts/fixtures/vulnerability-reports/README.md.
set -uo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
fixtures="$here/fixtures/vulnerability-reports"
failed=0

expect() {
  local want="$1" file="$2" got
  "$here/check-vulnerabilities.sh" --report "$fixtures/$file" \
    > /dev/null 2>&1
  got=$?
  if [ "$got" -eq "$want" ]; then
    echo "ok    exit $got  $file"
  else
    echo "FAIL  exit $got, expected $want  $file"
    failed=1
  fi
}

expect 0 clean.json
expect 1 vulnerable.json
expect 2 not-json.txt
expect 2 missing-projects.json
expect 2 empty-projects.json
expect 2 missing-sources.json
expect 2 unknown-version.json
expect 2 problems.json
expect 2 local-source.json
expect 2 other-https-source.json
expect 2 no-such-file.json

exit "$failed"
