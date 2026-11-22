# 0003. Permissions as data and deny-by-default authorization

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §5.2, §5.4, §6.4, §6.5, §6.7, §6.11, §7.2, §7.3, §7.5, §11 · architecture: [Application core](../architecture.md#4-application-core), [Authorization](../architecture.md#6-authorization) · ADR 0004

## Context

- Authorization must be checked on every operation, in the Application layer, and must refuse by default. It must work identically for every entry point (§5.2).
- Roles map to permission sets as data, so that custom project roles (§7.5) only add data and UI (§5.4).
- Projects the caller can't view must answer 404, not 403, so that their existence isn't revealed (§11).
- System permissions don't work until a System or Super Admin has enrolled in 2FA (§6.5).
- Rank rules apply to both project roles and system roles (§6.7, §7.3).
- **A request must not be able to reach into another project.** A request authorized for one project may still contain IDs from another project: a tag, an assignee, a neighbouring task in a move.
- **Tokens and OAuth connections have a scope** (§6.11): selected projects or all, read-only or read and write, with or without administration reads.
- **Sensitive actions need recent re-authentication** (§6.4).
- Presentation code can't see Domain types (ADR 0001), but the permission catalogs belong to Domain, whose invariants use them.

## Decision

- **Permission catalogs:** `ProjectPermission` and `SystemPermission` in Domain, each with stable codes.
- **Project roles** are rows in `project_roles`: name, rank and a set of permissions. The built-in Owner, Admin, Member and Viewer roles have fixed IDs and no project; custom roles will belong to a project. Memberships reference a role.
  - Code checks permissions, never role names.
  - The Owner role's ID appears only in the ownership invariants (exactly one Owner, transfer), never in access decisions.
- **System roles** are a fixed table in Domain: User → nothing; System Admin and Super Admin → their permissions (§6.7). The *effective* permissions are:
  - empty while the user must have 2FA but hasn't enrolled;
  - without `AccessProjectContent` outside the browser;
  - limited by the credential's scope for tokens and OAuth connections.
- **Every request declares exactly one authorization kind,** as a marker interface on the request:

  | Kind | Means |
  |---|---|
  | `IAnonymousRequest` | No actor needed |
  | `IUserRequest` | A signed-in actor |
  | `IProjectRequest` | The request names its project; the actor must be able to view it |
  | `ISystemRequest` | The request names its target user or project for the rank rule |
  | `IInternalRequest` | Only the System actor (background jobs, the emergency command) may run it; no adapter may call it |

  It also says whether it is an `ICommand` or an `IQuery`.
- **Every handler declares an `OperationPolicy`:** the required project or system permission, the channel category (ADR 0004), and whether it needs re-authentication. Handlers are internal to Application, so the policy can use Domain's catalogs without putting Domain types into the public request contracts. A registry collects the policies at startup.
- **Credential scopes** are a filter on effective access:
  - a project outside a credential's project list doesn't exist for it: `project.not_found`, and it is left out of lists;
  - a read-only credential may run only queries;
  - read-only administration needs the scope's administration choice;
  - creating a project needs a credential with access to all projects.
- **Re-authentication:** a policy marked `WithReauthentication()` requires the session's `reauthenticated_at` to be at most 15 minutes old, otherwise `auth.reauthentication_required`. System access (`AccessProjectContent`) requires the same on every request and live-connection join that relies on it, whatever the operation, because it depends on how access was obtained rather than on the operation.
- **The authorization step in the pipeline** checks, in this order: actor, channel, scope, project visibility (membership, then a Super Admin's system access, otherwise 404), permission and the rank rule (a project's Owner counts as the target for `ManageAllProjects`), and last re-authentication. It refuses requests whose handler has no policy, and hands the handler the effective permissions and rank, and whether access came through a system permission.
- **Everything a request references is looked up inside the authorized project.** Repositories and read services take the authorized project's ID. A tag, column, assignee, neighbouring task or attachment from another project is "not found".
- **Finer rules live in the domain and in handlers:** rank rules for members, assignability, trash visibility, and "no reassigning a project to yourself without AccessProjectContent".
- **Architecture tests** fail the build if a request implements zero or several authorization kinds, a handler has no policy, or a policy doesn't fit its kind.

## Alternatives considered

- **ASP.NET Core authorization policies on endpoints.** They belong to the HTTP layer, so MCP tools would need a second implementation, which §5.2 forbids.
- **ASP.NET Core's `IAuthorizationService` inside Application.** Ties the Application layer to ASP.NET Core.
- **Checking role names.** Forbidden (§5.4); custom roles would need code changes.
- **Permissions per member instead of per role.** More flexible than required and harder to reason about.
- **Trusting IDs within a request once the project is authorized.** The classic insecure-direct-object-reference hole.
- **Declarations as static members on the request records.** The most visible place, but the permission is a Domain type, and presentation code, which builds the requests, can't see Domain. Mirroring the catalogs in Application would duplicate them.
- **Scopes as separate permission codes** (`tasks:write`, `members:read`, …, as many OAuth servers do). Fine-grained, but every operation would need a second set of codes, and users would face a long list of checkboxes. Project list, read-only and administration cover what a misled agent or a leaked token could do; finer scopes can be added on the same filter later.
- **Asking for the password again on every sensitive action** (no time window). Simplest, but tiring in the admin area, where several sensitive actions often follow one another.

## Consequences

- Forgetting authorization is impossible: an undeclared operation fails the tests and is refused at runtime.
- Custom roles (§7.5) need only a role editor.
- Answering 404 before validation means a hidden project reveals nothing, not even which fields would be invalid. The same holds for projects outside a credential's scope.
- The authorization tests (ADR 0024) can list every operation automatically, and include a cross-project case for every request that takes references.
- A handler's policy is the one place to look up how an operation is authorized.
