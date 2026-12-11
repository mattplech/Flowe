// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Tags.ListTags;

internal sealed class ListTagsHandler(ProjectAccessContext projectAccess, ITagReader tags)
    : IQueryHandler<ListTags, IReadOnlyList<TagSummary>>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.Project(ProjectPermission.View, OperationCategory.ProjectWork);

    public async Task<Result<IReadOnlyList<TagSummary>>> HandleAsync(ListTags query, CancellationToken cancellationToken) =>
        Result.Success(await tags.ListAsync(projectAccess.Access.ProjectId, cancellationToken));
}
