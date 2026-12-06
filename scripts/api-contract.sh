#!/bin/sh
# api-contract — the committed OpenAPI document and generated TypeScript client match the backend
# (plan 0001 step 5, amendments A-4/A-5). Needs a Release build of backend/Secorcard.slnx first
# (check step backend-build). Writes only to a temp directory; never edits tracked files.
#
# Fix a red result by regenerating both files and committing them:
#   dotnet backend/src/WebAPI/bin/Release/net10.0/WebAPI.dll --export-openapi frontend/openapi.json
#   npm ci --prefix tools/openapi-gen && npm run --prefix tools/openapi-gen gen
set -eu

root=$(cd "$(dirname "$0")/.." && pwd)
dll="$root/backend/src/WebAPI/bin/Release/net10.0/WebAPI.dll"
tmp=$(mktemp -d)
trap 'rm -r "$tmp"' EXIT INT TERM

[ -f "$dll" ] || { echo "api-contract: $dll missing — run the backend-build step first" >&2; exit 1; }

# 1. The backend's OpenAPI document equals the committed frontend/openapi.json.
DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 dotnet "$dll" --export-openapi "$tmp/openapi.json"
if ! cmp -s "$tmp/openapi.json" "$root/frontend/openapi.json"; then
  echo "api-contract: frontend/openapi.json is stale — the backend API changed (diff below; fix: see header)" >&2
  diff "$root/frontend/openapi.json" "$tmp/openapi.json" | head -40 >&2 || true
  exit 1
fi

# 2. The generated client equals the committed frontend/src/api/schema.d.ts.
npm ci --prefix "$root/tools/openapi-gen" --no-audit --no-fund --silent
(cd "$root/tools/openapi-gen" && npx --no-install openapi-typescript "$tmp/openapi.json" -o "$tmp/schema.d.ts" --silent)
if ! cmp -s "$tmp/schema.d.ts" "$root/frontend/src/api/schema.d.ts"; then
  echo "api-contract: frontend/src/api/schema.d.ts is stale or hand-edited (diff below; fix: see header)" >&2
  diff "$root/frontend/src/api/schema.d.ts" "$tmp/schema.d.ts" | head -40 >&2 || true
  exit 1
fi

echo "api-contract: openapi.json and schema.d.ts match the backend"
