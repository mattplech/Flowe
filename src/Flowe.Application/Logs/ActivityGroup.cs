// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Logs;

/// <summary>The groups of actions the activity log's action type filter offers (requirements §10.1).</summary>
public enum ActivityGroup
{
    /// <summary>Creating, editing and moving tasks, and their assignees and tags.</summary>
    Tasks,

    /// <summary>Creating, renaming, recoloring and moving columns.</summary>
    Columns,

    /// <summary>Invitations and members: inviting, answering, revoking, role changes, removing and leaving.</summary>
    Members,

    /// <summary>The project itself: its creation, name, description and color, and its ownership.</summary>
    Project,

    /// <summary>The tags of tasks and the project's own tags, apart from what the trash does with tags.</summary>
    Tags,

    /// <summary>
    /// Moving tasks, columns and tags to the trash, restoring them and deleting them permanently
    /// (requirements §8.8). Deleting a project tag isn't part of it: project tags have no trash.
    /// </summary>
    Trash,
}

/// <summary>Which actions belong to which group; every action belongs to exactly one.</summary>
public static class ActivityGroups
{
    private static readonly Dictionary<ActivityGroup, string[]> Actions = new()
    {
        [ActivityGroup.Tasks] =
        [
            ActivityActions.TaskCreated,
            ActivityActions.TaskUpdated,
            ActivityActions.TaskMoved,
            ActivityActions.TaskAssigneeAdded,
            ActivityActions.TaskAssigneeRemoved,
            ActivityActions.TaskTagAdded,
            ActivityActions.TaskTagRemoved,
        ],
        [ActivityGroup.Columns] =
        [
            ActivityActions.ColumnCreated,
            ActivityActions.ColumnRenamed,
            ActivityActions.ColumnRecolored,
            ActivityActions.ColumnMoved,
        ],
        [ActivityGroup.Members] =
        [
            ActivityActions.MemberInvited,
            ActivityActions.InvitationRoleChanged,
            ActivityActions.InvitationRevoked,
            ActivityActions.InvitationAccepted,
            ActivityActions.InvitationDeclined,
            ActivityActions.MemberRoleChanged,
            ActivityActions.MemberRemoved,
            ActivityActions.MemberLeft,
        ],
        [ActivityGroup.Project] =
        [
            ActivityActions.ProjectCreated,
            ActivityActions.ProjectUpdated,
            ActivityActions.OwnershipTransferred,
        ],
        [ActivityGroup.Tags] =
        [
            ActivityActions.TagCreated,
            ActivityActions.TagRenamed,
            ActivityActions.TagRecolored,
            ActivityActions.ProjectTagCreated,
            ActivityActions.ProjectTagRenamed,
            ActivityActions.ProjectTagRecolored,
            ActivityActions.ProjectTagDeleted,
        ],
        [ActivityGroup.Trash] =
        [
            ActivityActions.TaskDeleted,
            ActivityActions.TaskRestored,
            ActivityActions.TaskPurged,
            ActivityActions.ColumnDeleted,
            ActivityActions.ColumnRestored,
            ActivityActions.ColumnPurged,
            ActivityActions.TagDeleted,
            ActivityActions.TagRestored,
            ActivityActions.TagPurged,
        ],
    };

    /// <summary>The actions of a group.</summary>
    public static IReadOnlyList<string> ActionsOf(ActivityGroup group) => Actions[group];
}
