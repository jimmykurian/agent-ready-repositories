#!/usr/bin/env bash
# Fails when any direct or transitive NuGet package has a known
# vulnerability, and fails when it cannot tell.
#
# `dotnet list package --vulnerable` prints a report but does not signal
# findings through its exit code, so this script reads the JSON report
# and sets the exit code itself.
#
# Exit codes: 0 no known vulnerability; 1 vulnerable packages found;
# 2 the audit could not be done.
#
# Usage: check-vulnerabilities.sh [options for dotnet list package]
#        check-vulnerabilities.sh --report FILE   (checks a saved
#        report; scripts/test-check-vulnerabilities.sh uses this)
set -euo pipefail

report="$(mktemp)"
trap 'rm -f "$report"' EXIT

if [ "${1:-}" = "--report" ]; then
  if ! cat "${2:-}" > "$report" 2> /dev/null; then
    echo "--report needs a readable file." >&2
    exit 2
  fi
elif ! dotnet list WorkItems.slnx package \
  --vulnerable --include-transitive --format json "$@" > "$report"; then
  echo "The vulnerability report could not be produced:" >&2
  cat "$report" >&2
  exit 2
fi

# A report that is not JSON, or lacks the fields read below, is not a
# clean report.
if ! jq -e '.version == 1
  and (.sources | type == "array")
  and (.projects | type == "array" and length > 0)
  and all(.projects[]; .path | type == "string")' \
  "$report" > /dev/null 2>&1; then
  echo "The vulnerability report is not in the expected format." >&2
  exit 2
fi

problems="$(jq '[.problems[]?] | length' "$report")"
if [ "$problems" -gt 0 ]; then
  echo "The vulnerability report has problems:" >&2
  jq -r '.problems[]? | "  \(.text // .)"' "$report" >&2
  exit 2
fi

# An empty report proves nothing unless a source that serves
# vulnerability data was consulted. A local folder has none, and a
# private HTTPS feed may have none either, so require nuget.org.
audit_source="https://api.nuget.org/"
consulted="$(jq --arg s "$audit_source" \
  '[.sources[]? | select(startswith($s))] | length' "$report")"
if [ "$consulted" -eq 0 ]; then
  echo "nuget.org was not consulted; cannot audit. Sources:" >&2
  jq -r '.sources[]? | "  \(.)"' "$report" >&2
  exit 2
fi

findings="$(jq '[.projects[]?.frameworks[]?
  | ((.topLevelPackages // []) + (.transitivePackages // []))[]
  | select((.vulnerabilities // []) | length > 0)] | length' "$report")"

if [ "$findings" -gt 0 ]; then
  echo "Vulnerable packages found: $findings" >&2
  jq -r '.projects[]? | .path as $p | .frameworks[]?
    | ((.topLevelPackages // []) + (.transitivePackages // []))[]
    | select((.vulnerabilities // []) | length > 0)
    | "  \($p): \(.id) \(.resolvedVersion) "
      + ([.vulnerabilities[] | "\(.severity) \(.advisoryurl)"] | join("; "))' \
    "$report" >&2
  exit 1
fi

echo "No vulnerable packages found."
