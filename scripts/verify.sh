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
)
(
  cd workora-api
  dotnet tool restore
  dotnet restore --locked-mode
  dotnet build --no-restore
  dotnet test --no-build
  dotnet ef migrations has-pending-model-changes --no-build --project src/Workora.Infrastructure --startup-project src/Workora.Api
)
