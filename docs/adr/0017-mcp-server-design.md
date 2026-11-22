# 0017. MCP server design

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §5.2, §5.3, §6.10, §6.11, §8.8, §9.1, §12, §14.3, §16.1 · architecture: [Identifiers](../architecture.md#5-identifiers), [MCP server](../architecture.md#17-mcp-server) · ADR 0004, ADR 0011

## Context

The MCP server at `/mcp` uses the official C# SDK over Streamable HTTP (§4.1). It offers everything the REST API does except browser-only operations, through tools designed for agents rather than copies of REST endpoints (§12). It must also:

- set tool annotations correctly;
- return error messages that tell the agent what to do differently;
- report rate limits as MCP errors (§14.3);
- attribute every action to the user and the client (§5.3);
- check the `Origin` header, and never accept cookies.

**Agents are easily misled.** An agent decides by reading text, and some of that text was written by other people: task titles, descriptions, checklist items. Instructions hidden in that text (prompt injection) may be followed, and Flowe can't tell. The safe assumption is that an agent may do anything its credential allows. What a credential allows must therefore be small, and limited in ways the agent can't talk its way around (§12).

## Decision

- **Transport:** `ModelContextProtocol.AspNetCore` in stateless mode. Every request carries its own token, and the server sends nothing unprompted. If the SDK's stateless mode turns out to be insufficient, sessions are kept minimal.
- **Authentication:** MCP-type personal tokens and OAuth tokens (ADR 0013), accepted only at `/mcp`. A present `Origin` that isn't Flowe's own origin is rejected.
- **Limits on what an agent can do:**
  - **Scope** (ADR 0011): by default a credential sees only the projects chosen for it, and only reads.
  - **Browser-only categories** (ADR 0004): no membership, destructive or credential operations. The membership tools (`invite_member`, `change_member_role`, `remove_member`, `accept_invitation`, `decline_invitation`, `leave_project`) don't exist; agents can list members and invitations.
  - **Recoverable deletion:** what an agent deletes goes to the trash (§8.8); permanent deletion is browser-only.
  - **Rate limits** on writes per user, across channels (ADR 0018).
  - **Traceability:** every change appears in the activity log as "user (via client)".
- **Tools follow the credential.** The tool list offered to a client contains only tools its credential may use: no write tools for a read-only credential, no administration tools without the administration choice and the permission.
- **Tools** live in `Flowe.Mcp`, one class per feature. A tool:
  1. resolves references: task by task key or ID, column or tag by name or ID, project by key or ID, user by username, ID or `me`;
  2. calls the Application handler;
  3. formats the result.

  Tools contain no rules or permission checks.
- **Resolving names is an authorized query.** Names are resolved by Application queries that go through the full pipeline, so the scope and permissions apply to them too.
- **Ambiguous or unknown names** return an error listing the candidates the credential may see, e.g. "Column 'Doing' not found in WEB. Existing columns: To Do, In Progress, Done."
- **Lists change item by item:** tags and assignees are changed with `add_…` and `remove_…` tools. A "set the whole list" tool would silently undo a tag someone else added a moment earlier, which §9.1 forbids.
- **Results** are compact JSON: stable field names, no empty fields, timestamps in the user's zone (converted by `Flowe.Mcp`, ADR 0021), `version` on editable items, and a cursor on lists.
- **Concurrency:** update tools accept `version` optionally; their descriptions tell agents to pass it when they rewrite text they have read (§12).
- **Errors:** results are marked as errors and contain a sentence the agent can act on. Rate limits and a busy server say how long to wait.
- **Annotations:** read-only for queries, destructive for deletions and removals, idempotent where repeating changes nothing. A test checks them.
- **Uploads** accept base64 content within the normal size limits, with the request size limit raised by 4/3 to allow for base64 encoding.
- **Coverage test:** every operation allowed on MCP must have a tool, or be on a short, reviewed exemption list.
- **Delivery:** from step 7 on, every feature adds its tools in the same slice (§16.1).

## Alternatives considered

- **Generating tools from the REST endpoints.** Fast, but produces exactly the copy the requirements reject: ID-heavy parameters, verbose results, unhelpful errors.
- **Plain-text results.** Readable, but compact JSON is easier for agents to use reliably.
- **"Set list" tools for tags and assignees.** Convenient, but they overwrite concurrent changes.
- **Stateful MCP sessions.** No feature needs the server to start messages, ask the client questions, or request model completions.
- **Membership tools for agents.** Useful for onboarding, but membership decides who sees a project's data, and a misled agent could hand a project to an outsider.
- **Detecting prompt injection in task text.** No reliable method exists, and a false sense of safety would be worse than none. Limiting what the credential can do works regardless of what the agent reads.
- **Asking the user to confirm each change** (MCP elicitation). Depends on the client, needs stateful sessions, and users approving dozens of prompts stop reading them.

## Consequences

- Agents get a smaller, friendlier set of tools. The MCP layer is the only place that turns names into IDs; it does so through authorized queries.
- An agent with write access to a project can still edit and trash its tasks. The activity log shows what it did, and the trash keeps deletions recoverable for 30 days.
- Agents can't manage membership. People do that in the browser.
- MCP is tested through the SDK's client, as part of the generated authorization tests (ADR 0024).
