// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Projects;

namespace Flowe.Application.Members.AcceptInvitation;

internal sealed class AcceptInvitationHandler(
    IActorContext actorContext,
    IProjectRepository projects,
    IProjectReader projectReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<AcceptInvitation, ProjectSummary>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.Membership);

    public async Task<Result<ProjectSummary>> HandleAsync(AcceptInvitation command, CancellationToken cancellationToken)
    {
        var userId = Membership.UserIdOf(actorContext);
        if (await projects.GetForInvitationAnswerAsync(command.InvitationId, userId, cancellationToken) is not { } project)
        {
            return Errors.InvitationNotFound;
        }

        if (project.AcceptInvitation(command.InvitationId, userId, timeProvider.GetUtcNow()).Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return await projectReader.FindSummaryAsync(project.Id, userId, cancellationToken)
            ?? throw new InvalidOperationException("A project that was just joined can be read.");
    }
}
