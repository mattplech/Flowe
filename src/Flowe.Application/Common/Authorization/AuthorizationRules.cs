// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;
using Flowe.Domain.Sessions;
using Flowe.Domain.Users;

namespace Flowe.Application.Common.Authorization;

/// <summary>
/// The authorization decision: a pure function of the request's kind, its policy and the actor,
/// tested against rule tables copied from the requirements (ADR 0024). Each refusal reveals as
/// little as possible, so the checks run in a fixed order (architecture: Authorization).
/// </summary>
public static class AuthorizationRules
{
    /// <returns>Nothing when the request may run, otherwise why not.</returns>
    public static Error? Check(AuthorizationKind kind, OperationPolicy policy, Actor? actor, bool setupRequired)
    {
        // The System actor runs internal operations only, and only it runs them (ADR 0004).
        if (kind == AuthorizationKind.Internal || actor is { IsSystem: true })
        {
            return kind == AuthorizationKind.Internal && actor is { IsSystem: true } ? null : Errors.ChannelNotAllowed;
        }

        // Without a Super Admin nobody can sign in, so everything but setup waits for it.
        if (setupRequired && !policy.AvailableDuringSetup)
        {
            return Errors.SetupRequired;
        }

        if (kind.NeedsUser && actor?.UserId is null)
        {
            return Errors.Unauthenticated;
        }

        // Anonymous requests arrive without a credential, which only the web app sends.
        var channel = actor?.Channel ?? AccessChannel.Browser;
        return ChannelRules.Allows(policy.Category, channel) ? null : Errors.ChannelNotAllowed;
    }

    /// <summary>
    /// The second half of a project request's check, once its project is resolved: a project the
    /// actor can't view doesn't exist for them (404); then the policy's permission applies (403).
    /// </summary>
    /// <param name="policy">The operation's policy, which names the permission it needs.</param>
    /// <param name="access">The actor's access to the project, or none when they can't view it.</param>
    public static Error? CheckProject(OperationPolicy policy, ProjectAccess? access)
    {
        var permission = policy.Permission
            ?? throw new ArgumentException("Only policies of project requests name a project permission.", nameof(policy));
        return access is null || !access.Has(ProjectPermission.View) ? Errors.ProjectNotFound
            : access.Has(permission) ? null
            : Errors.Forbidden;
    }

    /// <summary>
    /// The second half of a system request's check: the actor's effective system permissions must
    /// include the policy's (requirements §6.7), otherwise the request is forbidden.
    /// </summary>
    public static Error? CheckSystem(OperationPolicy policy, IReadOnlySet<SystemPermission> permissions)
    {
        var permission = policy.SystemPermission
            ?? throw new ArgumentException("Only policies of system requests name a system permission.", nameof(policy));
        return permissions.Contains(permission) ? null : Errors.SystemPermissionMissing;
    }

    /// <summary>
    /// The last check, so the web app asks for the password only when the action would otherwise be
    /// allowed: an operation that needs re-authentication runs only within 15 minutes of the last
    /// confirmation (requirements §6.4).
    /// </summary>
    public static Error? CheckReauthentication(OperationPolicy policy, Actor actor, DateTimeOffset now) =>
        !policy.RequiresReauthentication
        || (actor.ReauthenticatedAt is { } confirmedAt && Session.IsRecentReauthentication(confirmedAt, now))
            ? null
            : Errors.ReauthenticationRequired;
}
