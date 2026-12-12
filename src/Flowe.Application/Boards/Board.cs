// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Application.Members;
using Flowe.Application.Tags;
using Flowe.Application.Tasks;

namespace Flowe.Application.Boards;

/// <summary>
/// What opening a project's board loads (requirements §8.1, §14.5): the project, its columns in
/// board order, a summary of every task on the board, the tags, the members and what the user may do there.
/// </summary>
/// <param name="Project">The project, as the board's header shows it.</param>
/// <param name="Columns">The columns in board order; the done column is the last one.</param>
/// <param name="Tasks">Every task on the board, column by column in manual order; full details load when a task is opened.</param>
/// <param name="Tags">The tags of the project's tasks, in the order they were created, which tasks name by ID.</param>
/// <param name="Members">The project's members, highest role first, whom tasks' assignees name by ID.</param>
/// <param name="Permissions">The user's permissions in the project, which decide the controls shown.</param>
/// <param name="SortModes">
/// The user's own sort mode of each column they don't see in manual order, by column ID
/// (requirements §8.4); a column left out is in manual order.
/// </param>
public sealed record Board(
    BoardProject Project,
    IReadOnlyList<BoardColumn> Columns,
    IReadOnlyList<TaskSummary> Tasks,
    IReadOnlyList<TagSummary> Tags,
    IReadOnlyList<MemberSummary> Members,
    IReadOnlyList<PermissionCode> Permissions,
    IReadOnlyDictionary<Guid, SortMode> SortModes);

/// <summary>The project at the top of its board.</summary>
/// <param name="Id">The project's internal ID.</param>
/// <param name="Key">The project key, such as <c>WEB</c>.</param>
/// <param name="Name">The project's name.</param>
/// <param name="Description">The project's description, as Markdown; empty when it has none.</param>
/// <param name="Color">The color its icon is drawn in.</param>
/// <param name="TaskCount">The tasks on the board: not archived, not in the trash.</param>
/// <param name="MemberCount">How many members the project has.</param>
/// <param name="LastChangedAt">When anything in the project last changed (ADR 0042).</param>
/// <param name="Version">Increases with every edit of the name or description, for conflict detection (requirements §9.1).</param>
/// <param name="Favorite">Whether the user marked the project as one of their favorites (requirements §13.8).</param>
public sealed record BoardProject(
    Guid Id,
    string Key,
    string Name,
    string Description,
    Color Color,
    int TaskCount,
    int MemberCount,
    DateTimeOffset LastChangedAt,
    int Version,
    bool Favorite);

/// <summary>A column of a board (requirements §8.2).</summary>
/// <param name="Id">The column's internal ID.</param>
/// <param name="Name">The column's name, unique within the project regardless of letter case.</param>
/// <param name="Color">The column's color; the done column's is always green.</param>
/// <param name="IsDone">Whether this is the project's done column, which is always the last one.</param>
/// <param name="OrderKey">The column's place: columns sort by it, compared byte by byte (ADR 0008).</param>
/// <param name="TaskCount">The tasks in the column: not archived, not in the trash.</param>
/// <param name="Version">Increases with every edit of the name, color or settings; sent back with edits (requirements §9.1).</param>
/// <param name="Revision">Increases with every change, moves included.</param>
public sealed record BoardColumn(
    Guid Id,
    string Name,
    Color Color,
    bool IsDone,
    string OrderKey,
    int TaskCount,
    int Version,
    long Revision);
