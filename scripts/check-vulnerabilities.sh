#!/usr/bin/env bash
# Fails when any direct or transitive NuGet package has a known
# vulnerability. `dotnet list package --vulnerable` prints a report but
# does not signal findings through its exit code, so this script reads
# the JSON report and sets the exit code itself.
#
# Needs a package source that serves vulnerability data (nuget.org).
set -euo pipefail

report="$(mktemp)"
trap 'rm -f "$report"' EXIT

dotnet list WorkItems.slnx package \
  --vulnerable --include-transitive --format json "$@" > "$report"

problems="$(jq '[.problems[]?] | length' "$report")"
if [ "$problems" -gt 0 ]; then
  echo "The vulnerability report could not be produced:" >&2
  jq -r '.problems[]? | "  \(.text // .)"' "$report" >&2
  exit 2
fi

# A local folder source has no vulnerability data, so an empty report
# from one proves nothing. Require at least one online source.
online="$(jq '[.sources[]? | select(startswith("https://"))] | length' "$report")"
if [ "$online" -eq 0 ]; then
  echo "No online package source was consulted; cannot audit." >&2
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
