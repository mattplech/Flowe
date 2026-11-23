#!/usr/bin/env bash
# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Runs once, when the database container initializes an empty data directory. The superuser may
# sign in only from inside the container, over the Unix socket (`docker compose exec db psql
# --username postgres`), never over the network. Its password therefore protects nothing that the
# network can reach, even when it is the development default (ADR 0033).
#
# The first matching line of pg_hba.conf decides, so the rule goes first. The postgres image may
# source this file instead of executing it, so it changes no shell options and sets no variables.

: "${PGDATA:?PGDATA must be set}" "${POSTGRES_USER:?POSTGRES_USER must be set}"

sed -i "1i host all \"${POSTGRES_USER}\" all reject" "$PGDATA/pg_hba.conf"
