# Architecture Decision Records

An Architecture Decision Record (ADR) captures one significant design decision. Each ADR records:

- the situation that required the decision;
- what was decided;
- which alternatives were considered, and why they lost;
- what follows from the decision, good and bad.

The [architecture document](../architecture.md) describes the resulting design. The ADRs explain *why* it looks that way.

## Format

Every ADR has the same sections:

| Section | Contents |
|---|---|
| **Context** | The forces at play: requirements, constraints, problems with the obvious solution |
| **Decision** | What we do |
| **Alternatives considered** | Other options and why they weren't chosen |
| **Consequences** | What becomes easier or harder as a result |

The header lists the status, the date, any revisions and related sections. In it, `§` + number always refers to a section of [requirements.md](../requirements.md); architecture sections are linked by name.

## Statuses

| Status | Meaning |
|---|---|
| Proposed | Written and under review. Edited in place, so that it always reads as a new record: no revision notes, and no "earlier version" among the alternatives. An option that was dropped during review is listed as an alternative with the reason. |
| Accepted | Approved. From now on its decision isn't rewritten; see [Changing an accepted ADR](#changing-an-accepted-adr). It stays Accepted when a later ADR replaces only part of it. |
| Superseded by NNNN | Replaced as a whole by a later ADR, kept for history. |

ADRs 0001–0031 were accepted together with the architecture document on 2026-11-22.

## Index

| ADR | Title | Status |
|---|---|---|
| [0001](0001-clean-architecture-solution-structure.md) | Clean Architecture solution structure | Accepted |
| [0002](0002-use-case-pipeline-without-mediator-library.md) | Use-case pipeline without a mediator library | Accepted |
| [0003](0003-permissions-as-data-and-deny-by-default-authorization.md) | Permissions as data and deny-by-default authorization | Accepted |
| [0004](0004-access-channels-and-operation-categories.md) | Access channels and operation categories | Accepted |
| [0005](0005-persistence-with-ef-core-and-postgresql.md) | Persistence with EF Core and PostgreSQL | Accepted |
| [0006](0006-domain-events-and-transactional-logs.md) | Domain events and transactional logs | Accepted |
| [0007](0007-versions-revisions-and-row-locks.md) | Versions, revisions and row locks | Accepted |
| [0008](0008-fractional-ordering-keys.md) | Fractional ordering keys | Accepted |
| [0009](0009-soft-delete-and-trash.md) | Soft delete and trash | Accepted |
| [0010](0010-server-side-browser-sessions-and-csrf.md) | Server-side browser sessions and CSRF protection | Accepted |
| [0011](0011-personal-access-tokens.md) | Personal access tokens | Accepted |
| [0012](0012-two-factor-authentication-on-aspnet-core-identity.md) | Two-factor authentication on ASP.NET Core Identity | Accepted |
| [0013](0013-oauth-authorization-server-for-mcp.md) | OAuth authorization server for MCP | Accepted |
| [0014](0014-real-time-updates-with-signalr.md) | Real-time updates with SignalR | Accepted |
| [0015](0015-rest-api-conventions-and-versioning.md) | REST API conventions and versioning | Accepted |
| [0016](0016-openapi-and-typescript-client-generation.md) | OpenAPI and TypeScript client generation | Accepted |
| [0017](0017-mcp-server-design.md) | MCP server design | Accepted |
| [0018](0018-rate-limiting.md) | Rate limiting | Accepted |
| [0019](0019-file-storage.md) | File storage | Accepted |
| [0020](0020-background-jobs.md) | Background jobs | Accepted |
| [0021](0021-time-and-time-zones.md) | Time and time zones | Accepted |
| [0022](0022-frontend-stack.md) | Frontend stack | Accepted |
| [0023](0023-drag-and-drop-animation-and-virtualization.md) | Drag and drop, animation and virtualization | Accepted |
| [0024](0024-testing-strategy.md) | Testing strategy | Accepted |
| [0025](0025-ci-on-github-actions.md) | CI on GitHub Actions | Accepted |
| [0026](0026-container-image-and-deployment.md) | Container image and deployment | Accepted |
| [0027](0027-audit-log-visibility-and-integrity.md) | Audit log visibility and integrity | Accepted |
| [0028](0028-licensing-and-dependency-policy.md) | Licensing and dependency policy | Accepted |
| [0029](0029-secret-links-carry-tokens-in-the-url-fragment.md) | Secret links carry their token in the URL fragment | Accepted |
| [0030](0030-log-retention.md) | Log retention | Accepted |
| [0031](0031-revoking-access-during-a-password-reset.md) | Revoking access during a password reset | Accepted |
| [0032](0032-runtime-database-role-named-after-the-database.md) | Runtime database role named after the database | Accepted |
| [0033](0033-development-database-passwords-only-for-local-use.md) | Development database passwords only for local use | Accepted |
| [0034](0034-content-security-policy-allows-inline-styles.md) | The Content Security Policy allows inline styles | Accepted |
| [0035](0035-readable-text-logs-as-an-option.md) | Readable text logs as an option | Accepted |
| [0036](0036-password-strength-estimated-with-zxcvbn.md) | Password strength estimated with zxcvbn | Accepted |
| [0037](0037-design-tokens-follow-the-figma-design.md) | Design tokens follow the Figma design | Accepted |
| [0038](0038-dark-theme-in-the-figma-design.md) | Dark theme in the Figma design | Accepted |
| [0039](0039-drag-and-drop-settled-by-the-prototype.md) | Drag and drop settled by the prototype | Accepted |
| [0040](0040-transport-protections-behind-a-trusted-proxy.md) | Transport protections behind a trusted proxy | Accepted |
| [0041](0041-client-side-undo-for-removing-task-list-items.md) | Client-side undo for removing task list items | Accepted |
| [0042](0042-project-last-change-time-in-its-own-row.md) | A project's last change time in a row of its own | Accepted |
| [0043](0043-ci-on-pull-requests-with-end-to-end-tests-split-by-browser.md) | CI on pull requests, with the end-to-end tests split by browser | Accepted |
| [0044](0044-invite-links-keep-their-token-in-the-address-bar.md) | Invite links keep their token in the address bar | Accepted |
| [0045](0045-images-processed-with-skiasharp.md) | Images are processed with SkiaSharp | Accepted |
| [0046](0046-demo-mode-enters-sample-data-through-the-users-operations.md) | Demo mode enters its sample data through the users' operations | Accepted |

## Changing an accepted ADR

Every change to an accepted ADR is dated in its header, so a reader can tell what it said when.

- **A correction that leaves the decision as it was,** such as a renamed identifier, is made in place. A **Revised** line in the header gives the date and the change.
- **A decision replaced in part** by a later ADR keeps its text and its status, Accepted. A **Revised** line gives the date, names the part that was replaced and links the new ADR, e.g. `- **Revised:** 2026-11-24 (password rules: … ADR 0036 records that decision)`. The new ADR lists the old one under **Related**.
- **A decision replaced as a whole** gets a new ADR. The old one keeps its text; its status becomes `Superseded by NNNN (date)`, and its row in the index says so. The new ADR lists the old one under **Related**.

Each revision gets a **Revised** line of its own, the oldest first.

## Adding an ADR

1. Copy the structure of an existing ADR. Use the next free number and a short, lower-case, hyphenated title.
2. Set the status to *Proposed* and add a row to the index above.
3. Link it from the relevant section of the architecture document.
