#!/usr/bin/env bash
# Fails when any direct or transitive NuGet package has a known
# vulnerability. `dotnet list package --vulnerable` prints a report but
# does not signal findings through its exit code, so this script reads
# the JSON report and sets the exit code itself.
#
# Needs nuget.org as a package source. The script refuses to pass on a
# report from any other source: see the guard below.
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
