# 0040. Transport protections behind a trusted proxy

- **Status:** Accepted (2026-11-30)
- **Date:** 2026-11-30
- **Revised:** 2026-12-11 (correction: the instructions for operators moved from the README to [docs/self-hosting.md](../self-hosting.md); copying `docker-compose.https.yml` for another subnet is described there)
- **Related:** requirements §4.2, §14.3 · architecture: [Security](../architecture.md#22-security), [Deployment and operations](../architecture.md#28-deployment-and-operations), [Delivery plan](../architecture.md#31-delivery-plan) · ADR 0018, ADR 0026, ADR 0033

## Context

ADR 0026 and the architecture call for four transport protections: forwarded headers believed only from trusted proxies, a 308 redirect from plain HTTP to an HTTPS public URL, HSTS, and host-name filtering, all with `/health` exempt. They depend on each other. Behind Caddy, the app sees every request arrive over plain HTTP from Caddy's address. Unless it believes Caddy's `X-Forwarded-Proto`, the HTTPS redirect loops forever. Unless it believes `X-Forwarded-For`, every user shares Caddy's address and its per-IP limits (ADR 0018).

ADR 0026 trusted "the Compose network for the Caddy profile". Building it showed that this doesn't hold:

- **The whole Compose network is too wide.** When Docker forwards a published port through its userland proxy, as Docker Desktop does and as some Linux setups do, a direct client's connection reaches the app from the network's gateway, which is inside the network. A client could then send a forged `X-Forwarded-For` through the app's own published port and be believed.
- **Only one address should be trusted, and Docker gives a fixed address only on a network with a fixed subnet.** Two networks with the same subnet can't exist on one machine. A fixed subnet in `docker-compose.yml` would therefore stop a second stack on the same machine, such as the separate stack for the end-to-end tests that CONTRIBUTING describes. It could also stop a plain `docker compose up` on a machine where another network already uses that subnet.

Some building blocks of ASP.NET Core don't fit as they are:

- **Forwarded headers.** The middleware believes every sender when its lists of known proxies and networks are empty.
- **Host filtering.** The middleware has no per-path exemption. Its options are shared with the instance that the default host already puts first in the pipeline.
- **HTTPS redirect.** `UseHttpsRedirection` redirects to the request's own host with 307, not to the public URL with 308.

## Decision

- **`FLOWE_TRUSTED_PROXIES`** lists the trusted proxies: IP addresses or networks in CIDR notation, separated by commas. It is empty by default, and Compose passes it empty by default too. An entry that is neither an address nor a network stops the app at startup. Host bits in a network are dropped, so `10.0.0.5/24` means `10.0.0.0/24`. An IPv4 sender in its IPv6 form counts as itself.
- **What is believed:** only `X-Forwarded-For` and `X-Forwarded-Proto`, and only from a listed proxy. A chain of listed proxies is followed until the first sender that isn't listed. `X-Forwarded-Host` is never believed, because the public URL decides the host. While the list is empty, ASP.NET Core's forwarded-headers middleware isn't used at all.
- **Untrusted proxies are reported.** A request that carries `X-Forwarded-For` from a sender that isn't listed causes a warning in the log, at most once an hour. It names the sender and the setting.
- **Caddy moves into its own Compose file,** `docker-compose.https.yml`, which replaces the `https` profile:
  - The file gives the Compose network the fixed subnet `172.31.250.0/24`. Other containers get their addresses from `172.31.250.128/25`, so Caddy's fixed address, `172.31.250.2`, is never handed out to anything else.
  - Operators enable it in `.env` with `COMPOSE_FILE=docker-compose.yml:docker-compose.https.yml`, so that every `docker compose` command, upgrades included, uses both files.
  - Next to it they set `FLOWE_DOMAIN`, `FLOWE_PUBLIC_BASE_URL` and `FLOWE_TRUSTED_PROXIES=172.31.250.2`.
  - A plain `docker compose up` creates no fixed subnet, so local use and several stacks on one machine are unaffected.
- **Host filtering:** a request whose `Host` names anything but the public URL's host name gets a bare 400 with no body. The comparison ignores case and the port, because proxies and published ports change the port. Loopback names aren't accepted in addition. `/health` is exempt.
- **HTTPS redirect:** when the public URL is HTTPS and a request isn't HTTPS once the forwarded headers have been applied, it gets a 308 to the public URL's host with the same path and query. `/health` is exempt.
- **HSTS** on HTTPS responses only: `max-age=31536000` (one year), without `includeSubDomains` or `preload`. It isn't sent for `localhost`, `127.0.0.1` or `[::1]`, which NetEscapades.AspNetCore.SecurityHeaders leaves out by default; otherwise trying the HTTPS setup locally would make the browser insist on HTTPS for every app on `localhost`.
- **Order:** the untrusted-proxy warning and the forwarded headers come first, so that the request log, the rate limits and the redirect see the real client. The host filter and the redirect come after the security headers, so that refusals and redirects carry them too.

## Alternatives considered

- **Trusting the whole Compose network.** It is simpler, but on setups whose published port arrives from the network's gateway, a direct client could pose as any address.
- **Keeping the `https` profile with a fixed subnet in `docker-compose.yml`.** A second stack on one machine would no longer start, and a plain `docker compose up` could fail where the subnet is already taken. Adding a setting to change the subnet would add one more setting, and it would still have to be changed by anyone who runs a second stack.
- **Trusting Caddy's address by default in Compose.** HTTPS would then need one setting fewer. However, the operator already sets `FLOWE_DOMAIN`, `FLOWE_PUBLIC_BASE_URL` and `COMPOSE_FILE` to enable HTTPS, so the trusted proxy is set in the same place, explicitly, like any other proxy. A forgotten setting shows up as a redirect loop, and the log names the proxy and the setting.
- **Trusting proxies by host name,** such as `caddy`. A name has to be looked up again whenever the container's address changes, and the proxy may start after the app.
- **Accepting loopback names as well** (`localhost`, `127.0.0.1`), for requests made on the server itself. They wouldn't work anyway: with an HTTPS public URL they are redirected, the session cookie is `Secure` and isn't sent over plain HTTP, and the CSRF check compares `Origin` with the public URL.
- **A Problem Details body for a refused host name.** These requests come from rebinding pages and scanners, which don't read it.
- **`includeSubDomains` and `preload`.** Flowe may run on a subdomain of a domain whose other sites still use HTTP, and a preloaded domain can't easily leave the list.
- **ASP.NET Core's `UseHostFiltering` and `UseHttpsRedirection`.** The first can't exempt `/health`, and configuring it would also affect the instance the default host adds. The second redirects to the request's host with 307. Each replacement is a few lines of middleware built on the public URL.

## Consequences

- Behind Caddy or another listed proxy, the per-IP limits, the audit log and the request log see each client's own address, and the HTTPS redirect works without looping.
- Only one HTTPS stack per machine, which ports 80 and 443 already imply. A server where `172.31.250.0/24` is already taken needs a copy of `docker-compose.https.yml` with another subnet. The self-hosting guide, [docs/self-hosting.md](../self-hosting.md), explains how.
- Switching an existing installation to HTTPS changes its Compose network, so it is stopped with `docker compose down` first. Its volumes are kept.
- Operators of other reverse proxies must list them in `FLOWE_TRUSTED_PROXIES`. Until they do, the hourly warning tells them so.
- `COMPOSE_FILE` separates files with `:`, except on Windows, where it is `;`.
