#!/bin/sh
# backend-tests — runs backend/Secorcard.slnx tests selected by a trait filter (docs/testing.md)
# and fails when the selection ran zero tests (trap T4: a green step that tested nothing).
# Usage: sh scripts/backend-tests.sh --filter-trait "Category=Integration"
#        sh scripts/backend-tests.sh --filter-not-trait "Category=Integration"
# Needs a Release build first (check step backend-build).
#
# Exit code 8 ("zero tests ran") is ignored per test project: with a trait split, some projects
# legitimately match nothing. The total across the solution must still be > 0.
set -eu

root=$(cd "$(dirname "$0")/.." && pwd)
out=$(mktemp)
trap 'rm "$out"' EXIT INT TERM

rc=0
DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_CLI_UI_LANGUAGE=en \
  dotnet test --solution "$root/backend/Secorcard.slnx" -c Release --no-build -- "$@" --ignore-exit-code 8 \
  >"$out" 2>&1 || rc=$?
cat "$out"
[ "$rc" -eq 0 ] || exit "$rc"

# The summary may carry ANSI colour codes (Linux/CI terminal: "ESC[m  total: 60"); strip them first.
esc=$(printf '\033')
total=$(sed "s/${esc}\[[0-9;]*m//g" "$out" | sed -n 's/^[[:space:]]*total:[[:space:]]*\([0-9][0-9]*\).*/\1/p' | tail -1)
if [ -z "$total" ] || [ "$total" -eq 0 ]; then
  echo "backend-tests: the filter '$*' ran zero tests (trap T4) — check the trait names" >&2
  exit 1
fi
echo "backend-tests: $total tests ran for '$*'"
