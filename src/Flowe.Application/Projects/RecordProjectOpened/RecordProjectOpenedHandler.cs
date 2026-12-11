// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects.RecordProjectOpened;

internal sealed class RecordProjectOpenedHandler(
    IActorContext actorContext,
    ProjectAccessContext projectAccess,
    IProjectUserStates states,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<RecordProjectOpened, Unit>, IHasPolicy
{
    /// <summary>A personal setting about a project every member can see (architecture: Operation categories).</summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.View, OperationCategory.PersonalSettings);

    public async Task<Result<Unit>> HandleAsync(RecordProjectOpened command, CancellationToken cancellationToken)
    {
        var userId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Opening a project needs a signed-in user.");

        // Only members have recent projects; for anyone else who can view the project, there is nothing to record.
        if (await states.RecordOpenedAsync(projectAccess.Access.ProjectId, userId, timeProvider.GetUtcNow(), cancellationToken))
        {
            await unitOfWork.CommitAsync(cancellationToken);
        }

        return Unit.Value;
    }
}
