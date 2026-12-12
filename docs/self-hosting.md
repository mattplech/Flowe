# Running Flowe for others

This guide covers running Flowe on a server that other people use: its address, the database passwords, HTTPS, reverse proxies, backups, upgrades and logs. To try Flowe on your own machine, the [Quick start](../README.md#quick-start) is all you need.

## Contents

1. [Settings](#settings)
2. [Address](#address)
3. [Database passwords](#database-passwords)
4. [The app's port](#the-apps-port)
5. [HTTPS with the included Caddy](#https-with-the-included-caddy)
6. [Behind a reverse proxy of your own](#behind-a-reverse-proxy-of-your-own)
7. [Backups](#backups)
8. [Upgrading](#upgrading)
9. [Logs](#logs)

## Settings

Every setting is an environment variable, listed with its default in [.env.example](../.env.example). Copy it to `.env` and change what you need.

## Address

Set the address users open Flowe at, `FLOWE_PUBLIC_BASE_URL`, e.g. `https://flowe.example.com`. Flowe answers requests for any other host name, such as the server's IP address, with an empty 400 page; only `/health` answers under any name.

## Database passwords

Set your own database passwords (`FLOWE_DB_PASSWORD` and `FLOWE_DB_SUPERUSER_PASSWORD`) before the first start. The default owner password is public, so Flowe refuses to start with it unless its address is local. The database applies the passwords only when its volume is created.

To change the owner's password later, change it in PostgreSQL too, then set `FLOWE_DB_PASSWORD` and restart:

```sh
docker compose exec db psql --username postgres --command "ALTER ROLE flowe PASSWORD 'new password'"
```

The superuser can sign in only from inside the database container, as in this command, never over the network.

## The app's port

The app's port is published on `127.0.0.1` only. Docker's port publishing bypasses host firewalls such as `ufw`, so this keeps the unencrypted port private.

Without Caddy or another reverse proxy on the same machine, other machines can reach the app only if `FLOWE_HTTP_BIND` is set to `0.0.0.0`. The port then serves plain HTTP to anyone who can reach the server, whatever its firewall says, and passwords cross the network unencrypted. Do this only on a network you trust, and prefer [HTTPS](#https-with-the-included-caddy).

## HTTPS with the included Caddy

The included Caddy service obtains a certificate automatically. Point your domain's DNS at the server, then set these four in `.env` and run `docker compose up -d`:

```sh
COMPOSE_FILE=docker-compose.yml:docker-compose.https.yml   # on Windows, separate them with ; instead
FLOWE_DOMAIN=flowe.example.com
FLOWE_PUBLIC_BASE_URL=https://flowe.example.com
FLOWE_TRUSTED_PROXIES=172.31.250.2
```

`COMPOSE_FILE` adds Caddy to every `docker compose` command, upgrades included. `FLOWE_TRUSTED_PROXIES` is Caddy's fixed address: Flowe believes what Caddy reports about the client's address and HTTPS, and nobody else. Flowe then redirects plain HTTP to HTTPS and accepts requests only for its own host name.

To switch a running installation over, run `docker compose down` first, because the Compose network changes; the volumes are kept.

If `docker compose up` reports that the pool overlaps with another network, another network on the server already uses `172.31.250.0/24`. Copy `docker-compose.https.yml`, change the subnet and Caddy's address in the copy and in `FLOWE_TRUSTED_PROXIES`, and name the copy in `COMPOSE_FILE`.

## Behind a reverse proxy of your own

Set `FLOWE_TRUSTED_PROXIES` to the proxy's address, or its network, such as `10.0.0.0/24`. Otherwise Flowe ignores its `X-Forwarded-For` and `X-Forwarded-Proto` headers: every user appears to come from the proxy, and with an HTTPS address the site doesn't load, because Flowe keeps redirecting to HTTPS. The log warns about such a proxy once an hour.

## Backups

Back up three volumes: the database (`flowe-db`), uploaded files (`flowe-files`) and keys (`flowe-keys`). Without the keys volume, stored authenticator secrets and OAuth keys can't be read, and every browser has to become a known device again. Sessions are kept in the database, so nobody is signed out.

## Upgrading

```sh
git pull && docker compose up -d --build
```

Database migrations apply automatically.

## Logs

Logs are JSON, for log collectors. To read them yourself with `docker compose logs flowe`, set `FLOWE_LOG_FORMAT=text` for one readable line per entry.
