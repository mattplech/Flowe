@echo off
rem SPDX-License-Identifier: AGPL-3.0-or-later
rem
rem Runs what CI runs and regenerates the generated files, before a commit (CONTRIBUTING.md,
rem "Checking a change before committing"). scripts/check.sh is the same for POSIX shells.
rem
rem The end-to-end tests run against a Compose stack of their own, configured only from
rem .env.example and the variables set below, so neither the default stack nor the settings in
rem .env are touched. The stack and its volumes are deleted at the end, also when a step fails.
rem Every variable is set for this script only (setlocal).

setlocal EnableExtensions

set "E2E=1"
:arguments
if "%~1"=="" goto :start
if /i "%~1"=="--no-e2e" (
  set "E2E=0"
  shift
  goto :arguments
)
if /i "%~1"=="--help" goto :usage
if /i "%~1"=="-h" goto :usage
echo Unknown option: %~1 1>&2
call :usage 1>&2
exit /b 2

:usage
echo Usage: scripts\check.cmd [--no-e2e]
echo.
echo   --no-e2e   Skip the end-to-end tests and their Compose stack.
echo.
echo Environment:
echo   FLOWE_CHECK_PROJECT   Compose project name of the end-to-end stack (default flowe-check).
echo   FLOWE_CHECK_PORT      Port it is published on (default 8091).
exit /b 0

:start
rem The repository root, with an upper-case drive letter: Vitest fails to find its runner when
rem the path's drive letter is lower case.
for %%I in ("%~dp0..") do set "ROOT=%%~fI"
for %%D in (A B C D E F G H I J K L M N O P Q R S T U V W X Y Z) do (
  if /i "%ROOT:~0,1%"=="%%D" set "ROOT=%%D%ROOT:~1%"
)
cd /d "%ROOT%" || exit /b 1

rem Docker runs the integration tests' PostgreSQL and the end-to-end stack.
call :step "Check that Docker is running"
docker info >nul 2>&1 || (echo Docker is not running. 1>&2 & goto :fail)

rem ---- Backend ---------------------------------------------------------------------------------

rem A plain restore, not --locked-mode as in CI: it updates packages.lock.json after a change to
rem Directory.Packages.props, and the lock files are then listed below among the files to commit.
call :step "Restore .NET packages"
dotnet restore Flowe.slnx || goto :fail

call :step "Check .NET formatting (fix with: dotnet format Flowe.slnx)"
dotnet format Flowe.slnx --verify-no-changes --no-restore || goto :fail

call :step "Build the backend (regenerates web/openapi/flowe-v1.json)"
dotnet build Flowe.slnx --no-restore || goto :fail

call :step "Test the backend"
dotnet test --solution Flowe.slnx --no-build || goto :fail

rem ---- Web app ---------------------------------------------------------------------------------

cd web

call :step "Install the web app packages"
call npm ci || goto :fail

call :step "Regenerate the TypeScript client and the field limits"
call npm run api:generate || goto :fail

rem Vite's plugins write the route tree and the design tokens; building without the type check
rem first lets the checks below see the regenerated files.
call :step "Regenerate the route tree and design tokens"
call npx vite build || goto :fail

call :step "Lint the web app"
call npm run lint || goto :fail

call :step "Check web app formatting (fix with: npm run format)"
call npm run format:check || goto :fail

call :step "Type-check the web app"
call npm run typecheck || goto :fail

call :step "Test the web app"
call npm test || goto :fail

call :step "Check for known vulnerabilities"
call npm audit --audit-level=info || goto :fail

cd ..

rem ---- End-to-end tests ------------------------------------------------------------------------

if "%E2E%"=="0" goto :generated

if not defined FLOWE_CHECK_PROJECT set "FLOWE_CHECK_PROJECT=flowe-check"
if not defined FLOWE_CHECK_PORT set "FLOWE_CHECK_PORT=8091"
if /i "%FLOWE_CHECK_PROJECT%"=="flowe" (
  echo FLOWE_CHECK_PROJECT must not be 'flowe', the default stack: its volumes would be deleted. 1>&2
  exit /b 2
)

rem The variables take precedence over .env.example, which replaces .env for Compose; the tests
rem read the public URL and the setup code with the same settings.
set "COMPOSE_PROJECT_NAME=%FLOWE_CHECK_PROJECT%"
set "COMPOSE_ENV_FILES=.env.example"
set "FLOWE_HTTP_PORT=%FLOWE_CHECK_PORT%"
set "FLOWE_HTTP_BIND=127.0.0.1"
set "FLOWE_PUBLIC_BASE_URL=http://localhost:%FLOWE_CHECK_PORT%"
rem Every browser signs in from the same address and works as the same Super Admin, six
rem browsers at once, so every rate limit of .env.example is raised; the integration tests check
rem the limits themselves.
set "FLOWE_RATE_LIMIT_ANONYMOUS_PER_MINUTE=1000"
set "FLOWE_RATE_LIMIT_WRITES_BURST=1000"
set "FLOWE_RATE_LIMIT_WRITES_PER_SECOND=1000"
set "FLOWE_RATE_LIMIT_BOARD_LOADS_PER_MINUTE=1000"
set "FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_MINUTE=1000"
set "FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_DAY=10000"
set "FLOWE_RATE_LIMIT_CREDENTIAL_CREATIONS_PER_HOUR=1000"
set "FLOWE_RATE_LIMIT_UPLOADS_PER_MINUTE=1000"
set "FLOWE_RATE_LIMIT_SEARCHES_PER_MINUTE=1000"
set "FLOWE_RATE_LIMIT_LOG_QUERIES_PER_MINUTE=1000"
rem The setup test reads the setup code from the JSON log.
set "FLOWE_LOG_FORMAT=json"

rem A fresh database each run: the setup test needs one, and the test account's limits on
rem projects and project key checks run out after a few runs against the same stack.
call :step "Start the end-to-end stack %COMPOSE_PROJECT_NAME% at %FLOWE_PUBLIC_BASE_URL%"
docker compose down --volumes --remove-orphans || goto :fail
docker compose up --detach --build --wait || goto :e2e_failed

call :step "Install the Playwright browsers"
cd web
call npx playwright install || goto :e2e_failed

call :step "Run the end-to-end tests"
call npm run e2e || goto :e2e_failed
cd ..

call :stop_stack

rem ---- Generated files -------------------------------------------------------------------------

:generated
set GENERATED=web/openapi web/src/shared/api/schema.gen.ts web/src/shared/api/limits.gen.ts web/src/app/routeTree.gen.ts web/src/shared/tokens/tokens.gen.css "*packages.lock.json"

echo.
echo === Generated files
git diff --quiet -- %GENERATED%
if errorlevel 1 (
  echo Regenerated and not yet staged; review and commit them with the change:
  git diff --stat -- %GENERATED%
) else (
  echo Every generated file matches the index.
)

echo.
echo All checks passed.
exit /b 0

rem ---- Subroutines -----------------------------------------------------------------------------

:step
set "STEP=%~1"
echo.
echo === %~1
exit /b 0

:stop_stack
echo.
echo === Delete the end-to-end stack %COMPOSE_PROJECT_NAME%
cd /d "%ROOT%"
docker compose down --volumes --remove-orphans
exit /b 0

:e2e_failed
cd /d "%ROOT%"
docker compose logs --tail 200 flowe
call :stop_stack
goto :fail

:fail
echo.
echo FAILED: %STEP% 1>&2
exit /b 1
