# 0013. OAuth authorization server for MCP

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §4.3, §4.5, §5.3, §6.4, §6.11, §6.12, §10.2 · architecture: [Authentication](../architecture.md#13-authentication), [Security](../architecture.md#22-security), [Risks](../architecture.md#32-risks) · ADR 0011

## Context

**[Should]** Flowe acts as the OAuth authorization server for its own MCP endpoint, following the authorization part of the MCP specification current at implementation time (§6.12). That covers:

- metadata documents that let clients discover the server;
- the authorization code flow with PKCE;
- the ways the specification lets clients register themselves.

Any client must be able to connect without manual registration. Users name each connection and choose its scope on a consent screen, tokens work only at `/mcp`, and connections can be revoked in Settings → Connected apps. External identity providers are out of scope.

At the time of writing, the MCP specification:

- prefers **Client ID Metadata Documents**, where the client's ID is an HTTPS address of a document describing it;
- allows **Dynamic Client Registration** (RFC 7591);
- requires **resource indicators** (RFC 8707), where the client names the server it wants a token for.

Because registration is automatic and open, a client's name proves nothing: anyone can register a client called "Claude". The realistic attack isn't a user deliberately connecting a fake AI app. It is **consent phishing**: an attacker registers a client with their own redirect address, sends the user a link to Flowe's real consent page, and the user approves because the page and its domain look right. The authorization code then goes to the attacker. What the attacker can't fake is the redirect address, because that is where the code is sent.

## Decision

- **OpenIddict** runs inside the app as both authorization server and token validator, with its data in Flowe's database. Its ASP.NET Core integration, which parses OAuth requests and writes responses, is presentation code in `Flowe.Api`; its handlers call Application use cases for every decision. Its stores and the metadata-document fetcher are Infrastructure, behind Application ports (ADR 0001).
- **Flow:** authorization code with PKCE (S256 only); public clients only; access tokens valid for 1 hour; refresh tokens that rotate on every use.
- **Refresh-token reuse:** presenting an already-used refresh token revokes the whole connection, because it means the token was copied.
- **Redirect addresses** must be HTTPS, or loopback (`http://127.0.0.1:<port>`, `http://[::1]:<port>`, `http://localhost:<port>`) for apps on the user's own computer. HTTPS addresses are compared exactly. Loopback addresses are compared exactly except for the port, as RFC 8252 §7.3 requires, because a local app picks a free port each time it starts.
- **Audience:** the requested resource must be `{public URL}/mcp`. It becomes the token's audience, and `/mcp` checks it, so tokens are useless anywhere else. The MCP server never passes tokens on.
- **Revocation is immediate:** each request checks that the token and its authorization still exist.
- **Discovery:**
  - `/.well-known/oauth-protected-resource…` and `/.well-known/oauth-authorization-server`;
  - `401` responses from `/mcp` point to the metadata.
- **Client registration:**
  - **Client ID Metadata Documents:** when a client's ID is an HTTPS address, Flowe fetches the document behind it.
    - The fetch refuses private, loopback and link-local addresses. The check runs in the HTTP client's `ConnectCallback`, on the address actually connected to, and again for every redirect. Checking an earlier DNS answer instead would let a DNS server answer differently the second time.
    - It gives up after a few seconds and limits the size. At most a few fetches run at once (ADR 0018).
    - The result is cached according to the document's cache headers.
  - **Dynamic Client Registration:** `/oauth/register`, rate-limited per IP. Registrations that are never authorized are deleted after 7 days.
  - Whatever OpenIddict doesn't support natively is built on its application manager and event model. Its support is checked against the then-current release before step 9 starts.
- **Consent:** the authorization endpoint hands over to the web app's page `/connect/consent`. Approving needs re-authentication (ADR 0010) and goes through a browser-only API endpoint.
  - The page leads with where access will be sent: the redirect address's host name, or "an app on this computer" for loopback.
  - It shows the client's own name marked "unverified", and the verified domain when the client's ID is an HTTPS address.
  - It warns: approve only a connection you started yourself a moment ago.
  - The user names the connection (prefilled with the client's name) and chooses its scope, with the same choices and defaults as for tokens (ADR 0011).
- **Allowed clients:** the operator may list allowed redirect host names (`FLOWE_OAUTH_ALLOWED_REDIRECT_HOSTS`). When the list is set, other clients are refused before the consent page appears. It is empty by default.
- **Connections** are stored per user: name, client, verified domain, redirect host, scope, authorization time, last use, revocation. Access tokens carry the connection's ID, which becomes the actor's client name (§5.3), and the scope. Users revoke one connection or all at once. Authorizations and revocations are audited.
- **Keys:** signing and encryption keys are generated on first start and stored in the keys volume, protected with Data Protection. Temporary development keys would invalidate every token at each restart.

## Alternatives considered

- **Duende IdentityServer.** Mature, but commercially licensed.
- **Writing the OAuth server from scratch.** Too much security-critical code.
- **External identity providers.** Out of scope (§4.1, §15.4).
- **A built-in list of trusted client domains.** It would go out of date as AI apps come and go, and it would make the Flowe project the judge of which vendors are trustworthy. The operator's optional list gives the same protection where it is wanted.
- **Verifying client names.** There is no authority to verify them against; only a domain proven through a metadata document, or the redirect address, can be trusted.
- **Requiring Client ID Metadata Documents only** (no Dynamic Client Registration). Every client would have a proven domain, but clients that support only dynamic registration couldn't connect, which §6.12 requires.

## Consequences

- Client ID Metadata Documents, Dynamic Client Registration and resource indicators may need custom code on top of OpenIddict. So may loopback redirects with any port. The risk is listed in the architecture document.
- The safe document fetcher is security-critical and gets dedicated tests: private ranges, redirects, DNS rebinding, size and time limits.
- A phishing link still works if the user ignores the redirect host and the warning. Re-authentication, the scope chosen on the page, and revocation limit the damage.
- OAuth for the REST API **[Nice]** can later reuse the same server with a second audience.
