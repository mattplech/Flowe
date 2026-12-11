// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Logs;

/// <summary>
/// The groups of actions the activity log's action type filter offers (requirements §10.1). The
/// trash adds its own group when it arrives.
/// </summary>
public enum ActivityGroup
{
    /// <summary>Creating, editing, moving and deleting tasks, and their assignees and tags.</summary>
    Tasks,

    /// <summary>Creating, renaming, recoloring, moving and deleting columns.</summary>
    Columns,

    /// <summary>Invitations and members: inviting, answering, revoking, role changes, removing and leaving.</summary>
    Members,

    /// <summary>The project itself: its creation, name, description and color, and its ownership.</summary>
    Project,

    /// <summary>The tags of tasks and the project's own tags.</summary>
    Tags,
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
            ActivityActions.TaskDeleted,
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
            ActivityActions.ColumnDeleted,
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
            ActivityActions.TagDeleted,
            ActivityActions.ProjectTagCreated,
            ActivityActions.ProjectTagRenamed,
            ActivityActions.ProjectTagRecolored,
            ActivityActions.ProjectTagDeleted,
        ],
    };

    /// <summary>The actions of a group.</summary>
    public static IReadOnlyList<string> ActionsOf(ActivityGroup group) => Actions[group];
}
