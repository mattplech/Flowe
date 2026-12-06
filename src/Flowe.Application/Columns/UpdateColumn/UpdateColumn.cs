// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Boards;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Requests;
using Flowe.Domain.Columns;

namespace Flowe.Application.Columns.UpdateColumn;

/// <summary>
/// Renames or recolors a column (requirements §8.2). With a version, a column changed by someone
/// else since is refused with <c>concurrency.conflict</c>, which carries the column as it is now
/// (requirements §9.1).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="ColumnId">The column, which must belong to the project.</param>
/// <param name="Changes">What changes; a field left out stays as it is.</param>
public sealed record UpdateColumn(string ProjectKeyOrId, Guid ColumnId, ColumnChanges Changes)
    : ICommand<BoardColumn>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}

/// <summary>A column's new name or color; a field left out stays as it is.</summary>
/// <param name="Name">The new name, unique within the project regardless of letter case.</param>
/// <param name="Color">The new color. The done column's is always green.</param>
/// <param name="Version">The column's version the edit was made on, for conflict detection (requirements §9.1).</param>
/// <remarks>The length attribute only publishes the limit in the OpenAPI document; the validator checks it.</remarks>
public sealed record ColumnChanges(
    [property: Length(ColumnName.MinLength, ColumnName.MaxLength)] string? Name,
    Color? Color,
    int? Version);
