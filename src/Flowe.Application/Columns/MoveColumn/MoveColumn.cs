// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Boards;
using Flowe.Application.Common.Requests;

namespace Flowe.Application.Columns.MoveColumn;

/// <summary>
/// Moves a column next to another (requirements §8.2): right after <paramref name="After"/> if it
/// is still a column of the project, otherwise right before <paramref name="Before"/>, otherwise
/// last before the done column. The done column doesn't move, and no column goes after it. Moves
/// never conflict with edits (requirements §9.1).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="ColumnId">The column to move.</param>
/// <param name="After">The column it goes after.</param>
/// <param name="Before">The column it goes before.</param>
public sealed record MoveColumn(string ProjectKeyOrId, Guid ColumnId, Guid? After, Guid? Before)
    : ICommand<BoardColumn>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
