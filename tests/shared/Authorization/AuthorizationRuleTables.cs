// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Domain.Projects;
using Flowe.Domain.Users;

namespace Flowe.Tests.Authorization;

/// <summary>
/// Layer 1 of the authorization tests (ADR 0024): the rules as small tables, copied by hand from
/// the requirements, and the outcome they give an operation for an actor. The Application tests
/// compare the production decision function with them; the integration tests derive the expected
/// answer of every generated case from them (layer 3).
/// </summary>
internal static class AuthorizationRuleTables
{
    /// <summary>The channel table of requirements §6.10 and the architecture's Channels section.</summary>
    public static IReadOnlyList<(OperationCategory Category, bool Browser, bool RestApi, bool Mcp, bool System)> Channels { get; } =
    [
        // Category                                       Browser  REST API  MCP    System
        (OperationCategory.ProjectWork,                  true,    true,     true,  false),
        (OperationCategory.PersonalSettings,             true,    true,     true,  false),
        (OperationCategory.ReadOnlyAdministration,       true,    true,     true,  false),
        (OperationCategory.Membership,                   true,    false,    false, false),
        (OperationCategory.DestructiveAdministrative,    true,    false,    false, false),
        (OperationCategory.SignInAndCredentials,         true,    false,    false, false),
        (OperationCategory.Anonymous,                    true,    false,    false, false),
        (OperationCategory.Internal,                     false,   false,    false, true),
    ];

    /// <summary>The permission table of requirements §7.2: permission, then Owner, Admin, Member, Viewer.</summary>
    public static IReadOnlyList<(ProjectPermission Permission, bool Owner, bool Admin, bool Member, bool Viewer)> ProjectPermissions { get; } =
    [
        (ProjectPermission.View,              true, true,  true,  true),
        (ProjectPermission.CreateTask,        true, true,  true,  false),
        (ProjectPermission.UpdateTask,        true, true,  true,  false),
        (ProjectPermission.DeleteTask,        true, true,  true,  false),
        (ProjectPermission.ManageTags,        true, true,  true,  false),
        (ProjectPermission.ManageColumns,     true, true,  false, false),
        (ProjectPermission.ManageMembers,     true, true,  false, false),
        (ProjectPermission.ViewActivityLog,   true, true,  false, false),
        (ProjectPermission.PurgeTrash,        true, true,  false, false),
        (ProjectPermission.ManageProject,     true, false, false, false),
    ];

    public static bool ChannelAllows(OperationCategory category, AccessChannel channel)
    {
        var row = Channels.Single(row => row.Category == category);
        return channel switch
        {
            AccessChannel.Browser => row.Browser,
            AccessChannel.RestApi => row.RestApi,
            AccessChannel.Mcp => row.Mcp,
            AccessChannel.System => row.System,
            _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, "Not a channel."),
        };
    }

    public static bool RoleAllows(MemberRole role, ProjectPermission permission)
    {
        var row = ProjectPermissions.Single(row => row.Permission == permission);
        return role switch
        {
            MemberRole.Owner => row.Owner,
            MemberRole.Admin => row.Admin,
            MemberRole.Member => row.Member,
            MemberRole.Viewer => row.Viewer,
            _ => false,
        };
    }

    /// <summary>
    /// The error code the rules give, in the order of the architecture's Deny by default section,
    /// or none when the operation may run. Setup is complete; internal operations aren't covered,
    /// because no endpoint can call them.
    /// </summary>
    public static string? ExpectedRefusal(OperationDeclaration operation, ActorCase actor)
    {
        if (operation.Kind == AuthorizationKind.Anonymous)
        {
            return null;
        }

        if (!actor.SignedIn)
        {
            return "auth.unauthenticated";
        }

        if (!ChannelAllows(operation.Category, actor.Channel))
        {
            return "access.channel_not_allowed";
        }

        if (operation.Permission is { } permission)
        {
            if (actor.ProjectRole == MemberRole.None)
            {
                return "project.not_found";
            }

            if (!RoleAllows(actor.ProjectRole, permission))
            {
                return "access.forbidden";
            }
        }

        if (operation.SystemPermission is { } systemPermission && !SystemPermissionTable.Allows(actor.SystemRole, systemPermission))
        {
            return "access.forbidden";
        }

        return operation.Reauthentication && !actor.RecentlyReauthenticated ? "auth.reauthentication_required" : null;
    }
}

/// <summary>An actor's role in the project a case works in; <see cref="None"/> for someone who isn't a member.</summary>
internal enum MemberRole
{
    None,
    Owner,
    Admin,
    Member,
    Viewer,
}

/// <summary>Who sends a generated case: signed in or not, through which channel, with which roles.</summary>
internal sealed record ActorCase(
    string Name,
    bool SignedIn,
    AccessChannel Channel,
    SystemRole SystemRole,
    MemberRole ProjectRole,
    bool RecentlyReauthenticated)
{
    public override string ToString() => Name;
}
