// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Tags.RestoreTag;

internal sealed class RestoreTagHandler(
    ProjectAccessContext projectAccess,
    ITagRepository tags,
    ITagReader tagReader,
    IUnitOfWork unitOfWork) : ICommandHandler<RestoreTag, TagSummary>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageTags, OperationCategory.ProjectWork);

    public async Task<Result<TagSummary>> HandleAsync(RestoreTag command, CancellationToken cancellationToken)
    {
        // Under the project's lock, like every change to tag names (architecture: Concurrency).
        var projectId = projectAccess.Access.ProjectId;
        var catalog = await tags.LoadForChangeAsync(projectId, command.TagId, cancellationToken);
        if (catalog?.FindInTrash(command.TagId) is { } tag)
        {
            tag.Restore();
            await unitOfWork.CommitAsync(cancellationToken);
        }
        else if (catalog?.Find(command.TagId) is null)
        {
            return Errors.TagNotFound;
        }

        return await TagResults.ReadAsync(tagReader, projectId, command.TagId, cancellationToken);
    }
}
