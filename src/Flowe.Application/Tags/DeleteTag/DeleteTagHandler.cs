// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Tags.DeleteTag;

internal sealed class DeleteTagHandler(
    ProjectAccessContext projectAccess,
    IActorContext actorContext,
    ITagRepository tags,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<DeleteTag, Unit>, IHasPolicy
{
    /// <summary>Project work: the trash keeps what is deleted restorable (architecture: Operation categories).</summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageTags, OperationCategory.ProjectWork);

    public async Task<Result<Unit>> HandleAsync(DeleteTag command, CancellationToken cancellationToken)
    {
        if (await tags.GetForDeleteAsync(projectAccess.Access.ProjectId, command.TagId, cancellationToken) is not { } tag)
        {
            return Errors.TagNotFound;
        }

        var userId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Deleting a tag needs a signed-in user.");
        tag.MoveToTrash(userId, timeProvider.GetUtcNow());
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
