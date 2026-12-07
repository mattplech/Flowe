// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Logs;

/// <summary>The actions of activity entries: stable codes, which the activity log viewer will filter by.</summary>
public static class ActivityActions
{
    public const string ProjectCreated = "project.created";

    public const string ColumnCreated = "column.created";

    public const string ColumnRenamed = "column.renamed";

    public const string ColumnRecolored = "column.recolored";

    public const string ColumnMoved = "column.moved";

    public const string ColumnDeleted = "column.deleted";

    public const string TaskCreated = "task.created";

    public const string TaskUpdated = "task.updated";

    public const string TaskMoved = "task.moved";

    public const string TaskDeleted = "task.deleted";
}
