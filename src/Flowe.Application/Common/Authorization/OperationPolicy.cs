// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.RateLimiting;
using Flowe.Domain.Projects;
using Flowe.Domain.Users;

namespace Flowe.Application.Common.Authorization;

/// <summary>
/// How an operation is authorized, declared on its handler (ADR 0003): its category and whether it
/// needs re-authentication. Project operations name their project permission, system operations
/// their system permission.
/// </summary>
public sealed record OperationPolicy
{
    private OperationPolicy(OperationCategory category) => Category = category;

    public OperationCategory Category { get; }

    /// <summary>The project permission a project request needs (requirements §7.2); none for other kinds.</summary>
    public ProjectPermission? Permission { get; private init; }

    /// <summary>The system permission a system request needs (requirements §6.7); none for other kinds.</summary>
    public SystemPermission? SystemPermission { get; private init; }

    /// <summary>
    /// The user must have confirmed their identity within the last 15 minutes (requirements §6.4).
    /// Only browser-only operations need it, so tokens and agents never meet it.
    /// </summary>
    public bool RequiresReauthentication { get; private init; }

    /// <summary>
    /// The audit action a read-only system operation records before it runs: every use of a system
    /// permission is audited, and queries raise no domain events (architecture: Audit log).
    /// </summary>
    public string? AuditAction { get; private init; }

    /// <summary>
    /// The per-user limits a request counts against, such as board loads, in the order they are
    /// checked. Every command of a user counts against the write limit anyway (architecture: Rate limiting).
    /// </summary>
    public IReadOnlyList<RateLimitClass> RateLimits { get; private init; } = [];

    /// <summary>While setup is required, every other operation answers <c>setup.required</c> (requirements §6.2).</summary>
    public bool AvailableDuringSetup { get; private init; }

    /// <summary>For <c>IAnonymousRequest</c>s.</summary>
    public static OperationPolicy Anonymous() => new(OperationCategory.Anonymous);

    /// <summary>For <c>IUserRequest</c>s, in any category that a signed-in user's channel can allow.</summary>
    public static OperationPolicy User(OperationCategory category) =>
        category is OperationCategory.Anonymous or OperationCategory.Internal
            ? throw new ArgumentOutOfRangeException(nameof(category), category, "A user request needs an actor's category.")
            : new OperationPolicy(category);

    /// <summary>For <c>IProjectRequest</c>s: the permission the actor needs in the project, in a category a user's channel can allow.</summary>
    public static OperationPolicy Project(ProjectPermission permission, OperationCategory category) =>
        User(category) with { Permission = permission };

    /// <summary>For <c>ISystemRequest</c>s: the system permission the actor needs, in a category a user's channel can allow.</summary>
    public static OperationPolicy System(SystemPermission permission, OperationCategory category) =>
        User(category) with { SystemPermission = permission };

    /// <summary>For <c>IInternalRequest</c>s, which only the System actor runs.</summary>
    public static OperationPolicy Internal() => new(OperationCategory.Internal);

    public OperationPolicy DuringSetup() => this with { AvailableDuringSetup = true };

    /// <summary>Asks for re-authentication (requirements §6.4), which only browser-only categories can need.</summary>
    public OperationPolicy WithReauthentication() =>
        Category is OperationCategory.Membership or OperationCategory.DestructiveAdministrative or OperationCategory.SignInAndCredentials
            ? this with { RequiresReauthentication = true }
            : throw new InvalidOperationException($"Only browser-only operations need re-authentication, not {Category} ones.");

    /// <summary>For system queries: the audit action recorded each time one runs.</summary>
    public OperationPolicy AuditedAs(string action) => this with { AuditAction = action };

    public OperationPolicy WithRateLimits(params RateLimitClass[] rateLimits) => this with { RateLimits = rateLimits };
}
