#!/usr/bin/env bash
# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Runs what CI runs and regenerates the generated files, before a commit (CONTRIBUTING.md,
# "Checking a change before committing"). scripts/check.cmd is the same for Windows' cmd.
#
# The end-to-end tests run against a Compose stack of their own, configured only from
# .env.example and the variables set below, so neither the default stack nor the settings in .env
# are touched. The stack and its volumes are deleted at the end, also when a step fails.

set -Eeuo pipefail

usage() {
  cat <<'EOF'
Usage: scripts/check.sh [--no-e2e]

  --no-e2e   Skip the end-to-end tests and their Compose stack.

Environment:
  FLOWE_CHECK_PROJECT   Compose project name of the end-to-end stack (default flowe-check).
  FLOWE_CHECK_PORT      Port it is published on (default 8091).
EOF
}

e2e=true
for argument in "$@"; do
  case "$argument" in
    --no-e2e) e2e=false ;;
    -h | --help) usage; exit 0 ;;
    *) echo "Unknown option: $argument" >&2; usage >&2; exit 2 ;;
  esac
done

cd "$(dirname "$0")/.."
root=$(pwd)

current_step=''
step() {
  current_step=$1
  printf '\n=== %s\n' "$1"
}
fail() {
  printf '\nFAILED: %s\n' "$current_step" >&2
  exit 1
}
trap fail ERR

# Docker runs the integration tests' PostgreSQL and the end-to-end stack.
step 'Check that Docker is running'
docker info >/dev/null 2>&1 || { echo 'Docker is not running.' >&2; fail; }

# ---- Backend ------------------------------------------------------------------------------------

# A plain restore, not --locked-mode as in CI: it updates packages.lock.json after a change to
# Directory.Packages.props, and the lock files are then listed below among the files to commit.
step 'Restore .NET packages'
dotnet restore Flowe.slnx

step 'Check .NET formatting (fix with: dotnet format Flowe.slnx)'
dotnet format Flowe.slnx --verify-no-changes --no-restore

step 'Build the backend (regenerates web/openapi/flowe-v1.json)'
dotnet build Flowe.slnx --no-restore

step 'Test the backend'
dotnet test --solution Flowe.slnx --no-build

# ---- Web app ------------------------------------------------------------------------------------

cd web

step 'Install the web app packages'
npm ci

step 'Regenerate the TypeScript client and the field limits'
npm run api:generate

# Vite's plugins write the route tree and the design tokens; building without the type check
# first lets the checks below see the regenerated files.
step 'Regenerate the route tree and design tokens'
npx vite build

step 'Lint the web app'
npm run lint

step 'Check web app formatting (fix with: npm run format)'
npm run format:check

step 'Type-check the web app'
npm run typecheck

step 'Test the web app'
npm test

step 'Check for known vulnerabilities'
npm audit --audit-level=info

cd ..

# ---- End-to-end tests ---------------------------------------------------------------------------

if $e2e; then
  project=${FLOWE_CHECK_PROJECT:-flowe-check}
  port=${FLOWE_CHECK_PORT:-8091}
  if [[ $project == flowe ]]; then
    echo "FLOWE_CHECK_PROJECT must not be 'flowe', the default stack: its volumes would be deleted." >&2
    exit 2
  fi

  # Set for this script only. The variables take precedence over .env.example, which replaces
  # .env for Compose; the tests read the public URL and the setup code with the same settings.
  export COMPOSE_PROJECT_NAME=$project
  export COMPOSE_ENV_FILES=.env.example
  export FLOWE_HTTP_PORT=$port
  export FLOWE_HTTP_BIND=127.0.0.1
  export FLOWE_PUBLIC_BASE_URL=http://localhost:$port
  # Every browser signs in from the same address and works as the same Super Admin, six
  # browsers at once, so every rate limit of .env.example is raised; the integration tests check
  # the limits themselves.
  export FLOWE_RATE_LIMIT_ANONYMOUS_PER_MINUTE=1000
  export FLOWE_RATE_LIMIT_WRITES_BURST=1000
  export FLOWE_RATE_LIMIT_WRITES_PER_SECOND=1000
  export FLOWE_RATE_LIMIT_BOARD_LOADS_PER_MINUTE=1000
  export FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_MINUTE=1000
  export FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_DAY=10000
  export FLOWE_RATE_LIMIT_CREDENTIAL_CREATIONS_PER_HOUR=1000
  export FLOWE_RATE_LIMIT_UPLOADS_PER_MINUTE=1000
  export FLOWE_RATE_LIMIT_SEARCHES_PER_MINUTE=1000
  export FLOWE_RATE_LIMIT_LOG_QUERIES_PER_MINUTE=1000
  # The setup test reads the setup code from the JSON log.
  export FLOWE_LOG_FORMAT=json

  stop_stack() {
    printf '\n=== Delete the end-to-end stack %s\n' "$COMPOSE_PROJECT_NAME"
    cd "$root"
    docker compose down --volumes --remove-orphans || true
  }
  show_logs_and_fail() {
    cd "$root"
    docker compose logs --tail 200 flowe || true
    fail
  }

  # A fresh database each run: the setup test needs one, and the test account's limits on
  # projects and project key checks run out after a few runs against the same stack.
  step "Start the end-to-end stack $project at $FLOWE_PUBLIC_BASE_URL"
  docker compose down --volumes --remove-orphans
  trap stop_stack EXIT
  docker compose up --detach --build --wait || show_logs_and_fail

  cd web
  step 'Install the Playwright browsers'
  npx playwright install

  step 'Run the end-to-end tests'
  npm run e2e || show_logs_and_fail
  cd ..
fi

# ---- Generated files ----------------------------------------------------------------------------

trap - ERR
generated=(
  web/openapi
  web/src/shared/api/schema.gen.ts
  web/src/shared/api/limits.gen.ts
  web/src/app/routeTree.gen.ts
  web/src/shared/tokens/tokens.gen.css
  '*packages.lock.json'
)

printf '\n=== Generated files\n'
if git diff --quiet -- "${generated[@]}"; then
  echo 'Every generated file matches the index.'
else
  echo 'Regenerated and not yet staged; review and commit them with the change:'
  git diff --stat -- "${generated[@]}"
fi

printf '\nAll checks passed.\n'
