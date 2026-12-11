// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Logs;

/// <summary>The actions of activity entries: stable codes, which the activity log viewer will filter by.</summary>
public static class ActivityActions
{
    public const string ProjectCreated = "project.created";

    public const string ProjectUpdated = "project.updated";

    public const string OwnershipTransferred = "project.ownership_transferred";

    public const string ColumnCreated = "column.created";

    public const string ColumnRenamed = "column.renamed";

    public const string ColumnRecolored = "column.recolored";

    public const string ColumnMoved = "column.moved";

    public const string ColumnDeleted = "column.deleted";

    public const string TaskCreated = "task.created";

    public const string TaskUpdated = "task.updated";

    public const string TaskMoved = "task.moved";

    public const string TaskDeleted = "task.deleted";

    public const string TaskAssigneeAdded = "task.assignee_added";

    public const string TaskAssigneeRemoved = "task.assignee_removed";

    public const string TaskTagAdded = "task.tag_added";

    public const string TaskTagRemoved = "task.tag_removed";

    public const string TagCreated = "tag.created";

    public const string TagRenamed = "tag.renamed";

    public const string TagRecolored = "tag.recolored";

    public const string TagDeleted = "tag.deleted";

    public const string ProjectTagCreated = "project.tag_created";

    public const string ProjectTagRenamed = "project.tag_renamed";

    public const string ProjectTagRecolored = "project.tag_recolored";

    public const string ProjectTagDeleted = "project.tag_deleted";

    public const string MemberInvited = "member.invited";

    public const string InvitationRoleChanged = "member.invitation_role_changed";

    public const string InvitationRevoked = "member.invitation_revoked";

    public const string InvitationAccepted = "member.invitation_accepted";

    public const string InvitationDeclined = "member.invitation_declined";

    public const string MemberRoleChanged = "member.role_changed";

    public const string MemberRemoved = "member.removed";

    public const string MemberLeft = "member.left";
}
