// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Setup;

namespace Flowe.Application.Common.Pipeline;

/// <summary>
/// The authorization step of commands and queries alike. For a project request it then resolves
/// the project and the actor's access to it, and hands that access to the handler (architecture:
/// Authorization, Resolving project access).
/// </summary>
public sealed class RequestAuthorization(
    PolicyRegistry policies,
    IActorContext actorContext,
    SetupMode setupMode,
    IProjectAccessReader projectAccessReader,
    ProjectAccessContext projectAccessContext)
{
    public async Task<Error?> CheckAsync(object request, CancellationToken cancellationToken)
    {
        var requestType = request.GetType();
        var kind = AuthorizationKind.Of(requestType)
            ?? throw new InvalidOperationException($"{requestType.Name} declares no authorization kind, or several (ADR 0003).");
        var policy = policies.For(requestType);
        if (AuthorizationRules.Check(kind, policy, actorContext.Actor, setupMode.IsActive) is { } error)
        {
            return error;
        }

        if (request is not IProjectRequest projectRequest)
        {
            return null;
        }

        var userId = actorContext.Actor!.UserId!.Value;
        var access = await projectAccessReader.FindAsync(projectRequest.Project, userId, cancellationToken);
        if (AuthorizationRules.CheckProject(policy, access) is { } refusal)
        {
            return refusal;
        }

        projectAccessContext.Set(access!);
        return null;
    }
}
