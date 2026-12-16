#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
(
  cd workora-web
  npm ci
  npm run lint
  npm run typecheck
  npm test
  npm run build
  # Browser tests use synthetic API responses and the runner's bundled Chrome.
  if [[ "${GITHUB_ACTIONS:-}" == "true" ]]; then
    export CHROMIUM_PATH="$(command -v google-chrome)"
    test -x "$CHROMIUM_PATH"
    WORKORA_PORTAL_PREVIEW=1 npm run e2e -- tests/portal.spec.ts
  fi
)
(
  cd workora-api
  dotnet tool restore
  dotnet restore --locked-mode
  dotnet build --no-restore
  dotnet test --no-build
  dotnet ef migrations has-pending-model-changes --no-build --project src/Workora.Infrastructure --startup-project src/Workora.Api
)
