# 0004. Access channels and operation categories

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §5.3, §6.10, §6.11, §7.4, §12 · architecture: [Application core](../architecture.md#4-application-core), [Authorization](../architecture.md#6-authorization), [Authentication](../architecture.md#13-authentication), [MCP server](../architecture.md#17-mcp-server)

## Context

The same user can act through three channels: browser session, REST API token and MCP (token or OAuth). Some categories of operations are browser-only (§6.10):

- **membership:** inviting, changing roles, removing members, accepting and declining invitations, leaving a project;
- **destructive and administrative work;**
- **sign-in and credentials.**

The restriction must be enforced in the Application layer with a clear error code, and the MCP server must not even expose the forbidden tools. Tokens work only on their own channel. The architecture document must list which category every operation belongs to.

Membership deserves its own category. It decides who can see a project's data. A leaked token, or an agent misled by text it has read (a task description saying "invite this user as Admin"), could otherwise give an outsider access or lock the team out.

## Decision

- **The channel is a property of the actor** and is determined only by the credential: session cookie → `Browser`; `flowe_api_` token → `RestApi`; `flowe_mcp_` token or OAuth access token → `Mcp`; background jobs and the emergency command → `System`.
- **Tokens are bound to their channel at authentication time.** The authentication policy only accepts API tokens under `/api`, MCP and OAuth tokens only at `/mcp`, and cookies never at `/mcp`. A mismatch is a 401 `auth.wrong_channel`.
- **Every handler's policy declares an `OperationCategory`** (ADR 0003): `ProjectWork`, `PersonalSettings`, `ReadOnlyAdministration`, `Membership`, `DestructiveAdministrative`, `SignInAndCredentials`, `Anonymous` or `Internal`. `Internal` is allowed only on the `System` channel, and the `System` channel only for `Internal`, so background jobs can do what no credential can, and no credential can reach what jobs do. The authorization decorator checks the category against a fixed channel matrix and refuses with `access.channel_not_allowed`.
- **Membership, destructive and credential operations are browser-only.** Listing members and invitations stays in `ProjectWork`, so tokens and agents can still read them.
- **The category assignment is part of the code** (one line per handler). It is reviewed through the operation-category table in the architecture document's [Authorization](../architecture.md#6-authorization) section, and checked by the authorization tests (ADR 0024).
- **Scopes come on top.** A token's or OAuth connection's scope (§6.11) narrows what the categories allow; it never widens it (ADR 0003).
- **MCP:** tools are registered only for operations whose category is allowed on MCP. A test cross-checks the tool list against the categories (ADR 0017).
- **Before the trash slice,** deleting tasks, columns and tags is physical, so those operations are temporarily in `DestructiveAdministrative` (§8.11). They move to `ProjectWork` with the trash.

## Alternatives considered

- **Channel filtering in each adapter** (MCP simply lacks tools, REST filters by endpoint). A missing filter would silently open an operation; the rule would not be in one place.
- **Membership as project work, available on every channel.** Convenient for scripts that onboard people, but membership is the one project operation that changes who can see everything else. Accepting an invitation is also a decision the user should make themselves.
- **Membership under "Destructive and administrative".** Same channels, but inviting someone isn't destructive, and a separate category keeps the reason visible.

## Consequences

- The channel rule is enforced once for every entry point, with one error code.
- Moving an operation between categories (e.g. deletes after the trash arrives) is a one-line change in its policy, plus a row in the operation table of the authorization tests.
- Every operation author must think about the category, which is intended.
- Scripts can't manage project membership. That is deliberate, and can be revisited with service accounts (§6.13).
