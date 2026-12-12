// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Tags;
using Flowe.Domain.Projects;

namespace Flowe.Application.Trash.PurgeTag;

internal sealed class PurgeTagHandler(
    ProjectAccessContext projectAccess,
    ITagRepository tags,
    IUnitOfWork unitOfWork) : ICommandHandler<PurgeTag, Unit>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.PurgeTrash, OperationCategory.DestructiveAdministrative);

    public async Task<Result<Unit>> HandleAsync(PurgeTag command, CancellationToken cancellationToken)
    {
        // Tags in the trash are seen only with ManageTags (requirements §8.8).
        var access = projectAccess.Access;
        if (!access.Has(ProjectPermission.ManageTags)
            || await tags.GetForPurgeAsync(access.ProjectId, command.TagId, cancellationToken) is not { } tag)
        {
            return Errors.TagNotFound;
        }

        tag.Purge();
        tags.Remove(tag);
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
