#!/usr/bin/env bash
set -euo pipefail

repository_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
snapshot="$repository_root/openapi/gig-planner-v1.json"
mode="${1:-export}"

if [[ "$mode" == "--check" ]]; then
  previous="$(mktemp)"
  trap 'rm -f "$previous"' EXIT
  cp "$snapshot" "$previous"
fi

dotnet build "$repository_root/src/GigPlanner.Api/GigPlanner.Api.csproj" --no-restore

if [[ "$mode" == "--check" ]]; then
  cmp --silent "$previous" "$snapshot" || {
    echo "OpenAPI snapshot is stale. Run ./scripts/export-openapi.sh and commit openapi/gig-planner-v1.json." >&2
    exit 1
  }
elif [[ "$mode" != "export" ]]; then
  echo "Usage: ./scripts/export-openapi.sh [--check]" >&2
  exit 2
fi

echo "OpenAPI snapshot ready: $snapshot"
