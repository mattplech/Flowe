// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Trash;
using Flowe.Domain.Common;
using Flowe.Domain.Projects;
using Flowe.Domain.Tags;

namespace Flowe.Application.Tags.UpdateTag;

internal sealed class UpdateTagHandler(
    ProjectAccessContext projectAccess,
    ITagRepository tags,
    ITagReader tagReader,
    IUnitOfWork unitOfWork) : ICommandHandler<UpdateTag, TagSummary>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageTags, OperationCategory.ProjectWork);

    public async Task<Result<TagSummary>> HandleAsync(UpdateTag command, CancellationToken cancellationToken)
    {
        var projectId = projectAccess.Access.ProjectId;
        var catalog = await tags.LoadForChangeAsync(projectId, command.TagId, cancellationToken);
        if (catalog?.Find(command.TagId) is not { } tag)
        {
            return Errors.TagNotFound;
        }

        // The version is compared first: a stale edit is a conflict, whatever else is wrong with it.
        var changes = command.Changes;
        if (changes.Version is { } version && version != tag.Version)
        {
            return Errors.Conflict(await TagResults.ReadAsync(tagReader, projectId, tag.Id, cancellationToken));
        }

        var name = changes.Name is null ? null : TagName.Create(changes.Name);
        if (name is not null && catalog.CheckName(name, tag.Id) is { } nameError)
        {
            // The tag in the trash comes with the refusal, so the user can restore it instead.
            return catalog.FindInTrash(name) is { } trashed
                ? Errors.TagNameInTrash with { Current = new ItemInTrash(trashed.Id, trashed.Name.Value) }
                : Errors.FromDomain(nameError);
        }

        if (tag.Update(name, changes.Color?.ToDomain(), changes.Version).Error is { } error)
        {
            return error == Versions.Conflict
                ? Errors.Conflict(await TagResults.ReadAsync(tagReader, projectId, tag.Id, cancellationToken))
                : Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return await TagResults.ReadAsync(tagReader, projectId, tag.Id, cancellationToken);
    }
}
