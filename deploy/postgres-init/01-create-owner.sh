#!/usr/bin/env bash
# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Runs once, when the database container initializes an empty data directory. Creates Flowe's
# owner role, which is not a superuser, and the database it owns (architecture: Database roles).
# The app creates its runtime role itself, at every start.
#
# The postgres image may source this file instead of executing it, so it changes no shell options
# and leaves no variables behind. Secrets reach psql through the environment, never its arguments.

: "${FLOWE_DB_PASSWORD:?FLOWE_DB_PASSWORD must be set to the password of the database owner role}"

FLOWE_DB_USER="${FLOWE_DB_USER:-flowe}" FLOWE_DB_NAME="${FLOWE_DB_NAME:-flowe}" \
  psql --set=ON_ERROR_STOP=1 --no-psqlrc --username "$POSTGRES_USER" --dbname postgres <<'SQL'
\getenv owner FLOWE_DB_USER
\getenv database FLOWE_DB_NAME
\getenv password FLOWE_DB_PASSWORD
CREATE ROLE :"owner" LOGIN CREATEROLE PASSWORD :'password';
CREATE DATABASE :"database" OWNER :"owner";
SQL
