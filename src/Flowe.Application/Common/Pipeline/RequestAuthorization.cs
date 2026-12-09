// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Logs;
using Flowe.Application.Setup;
using Flowe.Application.Users;
using Flowe.Domain.Users;

namespace Flowe.Application.Common.Pipeline;

/// <summary>
/// The authorization step of commands and queries alike (architecture: Authorization, Deny by
/// default). For a project request it resolves the project and the actor's access to it, and
/// hands that access to the handler; for a system request it checks the actor's system
/// permissions. Re-authentication comes last, so the web app asks for the password only when the
/// action would otherwise be allowed.
/// </summary>
public sealed class RequestAuthorization(
    PolicyRegistry policies,
    IActorContext actorContext,
    SetupMode setupMode,
    IProjectAccessReader projectAccessReader,
    ProjectAccessContext projectAccessContext,
    IUserRepository users,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private static readonly IReadOnlySet<SystemPermission> NoPermissions = new HashSet<SystemPermission>();

    public async Task<Error?> CheckAsync(object request, CancellationToken cancellationToken)
    {
        var requestType = request.GetType();
        var kind = AuthorizationKind.Of(requestType)
            ?? throw new InvalidOperationException($"{requestType.Name} declares no authorization kind, or several (ADR 0003).");
        var policy = policies.For(requestType);
        var actor = actorContext.Actor;
        if (AuthorizationRules.Check(kind, policy, actor, setupMode.IsActive) is { } error)
        {
            return error;
        }

        if (!kind.NeedsUser)
        {
            return null;
        }

        var userId = actor!.UserId!.Value;
        if (request is IProjectRequest projectRequest)
        {
            var access = await projectAccessReader.FindAsync(projectRequest.Project, userId, cancellationToken);
            if (AuthorizationRules.CheckProject(policy, access) is { } refusal)
            {
                return refusal;
            }

            projectAccessContext.Set(access!);
        }

        if (kind == AuthorizationKind.System)
        {
            var user = await users.FindAsync(userId, cancellationToken);
            if (AuthorizationRules.CheckSystem(policy, user?.SystemPermissions ?? NoPermissions) is { } refusal)
            {
                return refusal;
            }
        }

        if (AuthorizationRules.CheckReauthentication(policy, actor, timeProvider.GetUtcNow()) is { } reauthentication)
        {
            return reauthentication;
        }

        if (policy.AuditAction is { } action)
        {
            await AuditAsync(action, cancellationToken);
        }

        return null;
    }

    /// <summary>
    /// A system query changes nothing, so its use of the permission is recorded here, before it
    /// runs and in a transaction of its own (architecture: Audit log).
    /// </summary>
    private async Task AuditAsync(string action, CancellationToken cancellationToken)
    {
        await using var scope = unitOfWork.Open();
        unitOfWork.Record(new SystemPermissionUsed(action));
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
