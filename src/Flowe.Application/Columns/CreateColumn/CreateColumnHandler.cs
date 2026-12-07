// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Boards;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Columns.CreateColumn;

internal sealed class CreateColumnHandler(
    ProjectAccessContext projectAccess,
    IColumnRepository columns,
    IBoardReader boards,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<CreateColumn, BoardColumn>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageColumns, OperationCategory.ProjectWork);

    public async Task<Result<BoardColumn>> HandleAsync(CreateColumn command, CancellationToken cancellationToken)
    {
        var projectId = projectAccess.Access.ProjectId;
        var projectColumns = await columns.LoadForChangeAsync(projectId, lockedColumnId: null, cancellationToken)
            ?? throw new InvalidOperationException("An authorized project has its columns.");

        var now = timeProvider.GetUtcNow();
        var added = projectColumns.Add(Guid.CreateVersion7(now), now);
        if (added.Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        columns.Add(added.Value!);
        await unitOfWork.CommitAsync(cancellationToken);
        return await ColumnResults.ReadAsync(boards, projectId, added.Value!.Id, cancellationToken);
    }
}
