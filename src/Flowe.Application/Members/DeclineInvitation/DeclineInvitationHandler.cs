// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Projects;

namespace Flowe.Application.Members.DeclineInvitation;

internal sealed class DeclineInvitationHandler(
    IActorContext actorContext,
    IProjectRepository projects,
    IUnitOfWork unitOfWork) : ICommandHandler<DeclineInvitation, Unit>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.Membership);

    public async Task<Result<Unit>> HandleAsync(DeclineInvitation command, CancellationToken cancellationToken)
    {
        var userId = Membership.UserIdOf(actorContext);
        if (await projects.GetForInvitationAnswerAsync(command.InvitationId, userId, cancellationToken) is not { } project)
        {
            return Errors.InvitationNotFound;
        }

        if (project.DeclineInvitation(command.InvitationId, userId).Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
