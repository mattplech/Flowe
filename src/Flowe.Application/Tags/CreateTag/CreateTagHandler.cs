// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;
using Flowe.Domain.Tags;

namespace Flowe.Application.Tags.CreateTag;

internal sealed class CreateTagHandler(
    ProjectAccessContext projectAccess,
    ITagRepository tags,
    ITagReader tagReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<CreateTag, TagSummary>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageTags, OperationCategory.ProjectWork);

    public async Task<Result<TagSummary>> HandleAsync(CreateTag command, CancellationToken cancellationToken)
    {
        var projectId = projectAccess.Access.ProjectId;
        var catalog = await tags.LoadForChangeAsync(projectId, lockedTagId: null, cancellationToken)
            ?? throw new InvalidOperationException("Without a tag to lock, the project's tags always load.");

        // A tag in the trash with the name comes back instead, with the new color (requirements §8.6).
        var now = timeProvider.GetUtcNow();
        var id = Guid.CreateVersion7(now);
        var added = catalog.Add(id, TagName.Create(command.Tag.Name), command.Tag.Color.ToDomain(), now);
        if (added.Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        if (added.Value!.Id == id)
        {
            tags.Add(added.Value);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return await TagResults.ReadAsync(tagReader, projectId, added.Value!.Id, cancellationToken);
    }
}
