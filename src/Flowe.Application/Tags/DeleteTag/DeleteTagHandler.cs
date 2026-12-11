// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Tags.DeleteTag;

internal sealed class DeleteTagHandler(
    ProjectAccessContext projectAccess,
    ITagRepository tags,
    IUnitOfWork unitOfWork) : ICommandHandler<DeleteTag, Unit>, IHasPolicy
{
    /// <summary>Destructive until the trash makes deleting reversible (architecture: Operation categories).</summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageTags, OperationCategory.DestructiveAdministrative);

    public async Task<Result<Unit>> HandleAsync(DeleteTag command, CancellationToken cancellationToken)
    {
        if (await tags.GetForDeleteAsync(projectAccess.Access.ProjectId, command.TagId, cancellationToken) is not { } tag)
        {
            return Errors.TagNotFound;
        }

        tag.Delete();
        tags.Remove(tag);
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
