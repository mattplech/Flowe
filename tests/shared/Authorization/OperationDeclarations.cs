// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.CleanUpExpiredCredentials;
using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Accounts.Reauthenticate;
using Flowe.Application.Accounts.SignIn;
using Flowe.Application.Accounts.SignOut;
using Flowe.Application.Boards.GetBoard;
using Flowe.Application.Columns.CreateColumn;
using Flowe.Application.Columns.DeleteColumn;
using Flowe.Application.Columns.MoveColumn;
using Flowe.Application.Columns.RestoreColumn;
using Flowe.Application.Columns.SetSortMode;
using Flowe.Application.Columns.UpdateColumn;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Files.DeleteOrphanedFiles;
using Flowe.Application.Files.GetFile;
using Flowe.Application.Invites.CreateInviteLink;
using Flowe.Application.Invites.ListInvites;
using Flowe.Application.Invites.RevokeInviteLink;
using Flowe.Application.Logs.GetTaskHistory;
using Flowe.Application.Logs.ListActivity;
using Flowe.Application.Members.AcceptInvitation;
using Flowe.Application.Members.ChangeInvitationRole;
using Flowe.Application.Members.ChangeMemberRole;
using Flowe.Application.Members.DeclineInvitation;
using Flowe.Application.Members.InviteMember;
using Flowe.Application.Members.LeaveProject;
using Flowe.Application.Members.ListMembers;
using Flowe.Application.Members.ListOwnInvitations;
using Flowe.Application.Members.ListProjectInvitations;
using Flowe.Application.Members.RemoveMember;
using Flowe.Application.Members.RevokeInvitation;
using Flowe.Application.Members.SearchInvitees;
using Flowe.Application.Profile.RemoveAvatar;
using Flowe.Application.Profile.UpdatePreferences;
using Flowe.Application.Profile.UpdateProfile;
using Flowe.Application.Profile.UploadAvatar;
using Flowe.Application.Projects.CheckProjectKey;
using Flowe.Application.Projects.CreateProject;
using Flowe.Application.Projects.CreateProjectTag;
using Flowe.Application.Projects.DeleteProject;
using Flowe.Application.Projects.DeleteProjectTag;
using Flowe.Application.Projects.GetProject;
using Flowe.Application.Projects.ListOwnProjects;
using Flowe.Application.Projects.RecordProjectOpened;
using Flowe.Application.Projects.SetFavorite;
using Flowe.Application.Projects.TransferOwnership;
using Flowe.Application.Projects.UpdateProject;
using Flowe.Application.Projects.UpdateProjectTag;
using Flowe.Application.Registration.CheckInviteLink;
using Flowe.Application.Registration.Register;
using Flowe.Application.Setup.CompleteSetup;
using Flowe.Application.Setup.GetSystemStatus;
using Flowe.Application.Tags.CreateTag;
using Flowe.Application.Tags.DeleteTag;
using Flowe.Application.Tags.ListTags;
using Flowe.Application.Tags.RestoreTag;
using Flowe.Application.Tags.UpdateTag;
using Flowe.Application.Tasks.AddTaskAssignee;
using Flowe.Application.Tasks.AddTaskTag;
using Flowe.Application.Tasks.CreateTask;
using Flowe.Application.Tasks.DeleteTask;
using Flowe.Application.Tasks.GetTask;
using Flowe.Application.Tasks.MoveTask;
using Flowe.Application.Tasks.RemoveTaskAssignee;
using Flowe.Application.Tasks.RemoveTaskTag;
using Flowe.Application.Tasks.RestoreTask;
using Flowe.Application.Tasks.UpdateTask;
using Flowe.Application.Trash.EmptyTrash;
using Flowe.Application.Trash.GetTrash;
using Flowe.Application.Trash.PurgeColumn;
using Flowe.Application.Trash.PurgeExpiredTrash;
using Flowe.Application.Trash.PurgeTag;
using Flowe.Application.Trash.PurgeTask;
using Flowe.Domain.Projects;
using Flowe.Domain.Users;

namespace Flowe.Tests.Authorization;

/// <summary>
/// Layer 2 of the authorization tests (ADR 0024): one hand-written row per operation, the
/// architecture's operation table in test form. The Application tests compare the rows with the
/// code's policies; the integration tests generate the wiring cases from them (layer 3).
/// Reviewers compare the rows with the architecture.
/// </summary>
internal static class OperationDeclarations
{
    public static IReadOnlyList<OperationDeclaration> All { get; } =
    [
        new(typeof(GetSystemStatus), AuthorizationKind.Anonymous, OperationCategory.Anonymous, IsCommand: false, DuringSetup: true, Permission: null),
        new(typeof(CompleteSetup), AuthorizationKind.Anonymous, OperationCategory.Anonymous, IsCommand: true, DuringSetup: true, Permission: null),
        new(typeof(SignIn), AuthorizationKind.Anonymous, OperationCategory.Anonymous, IsCommand: true, DuringSetup: false, Permission: null),
        new(typeof(Register), AuthorizationKind.Anonymous, OperationCategory.Anonymous, IsCommand: true, DuringSetup: false, Permission: null),
        new(typeof(CheckInviteLink), AuthorizationKind.Anonymous, OperationCategory.Anonymous, IsCommand: false, DuringSetup: false, Permission: null),
        new(typeof(GetCurrentSession), AuthorizationKind.User, OperationCategory.SignInAndCredentials, IsCommand: false, DuringSetup: false, Permission: null),
        new(typeof(Reauthenticate), AuthorizationKind.User, OperationCategory.SignInAndCredentials, IsCommand: true, DuringSetup: false, Permission: null),
        new(typeof(SignOut), AuthorizationKind.User, OperationCategory.SignInAndCredentials, IsCommand: true, DuringSetup: false, Permission: null),
        new(typeof(UpdateProfile), AuthorizationKind.User, OperationCategory.PersonalSettings, IsCommand: true, DuringSetup: false, Permission: null),
        new(typeof(UpdatePreferences), AuthorizationKind.User, OperationCategory.PersonalSettings, IsCommand: true, DuringSetup: false, Permission: null),
        new(typeof(UploadAvatar), AuthorizationKind.User, OperationCategory.PersonalSettings, IsCommand: true, DuringSetup: false, Permission: null),
        new(typeof(RemoveAvatar), AuthorizationKind.User, OperationCategory.PersonalSettings, IsCommand: true, DuringSetup: false, Permission: null),

        // Personal settings about a project: every member may change their own (requirements §8.4, §13.8).
        new(typeof(SetFavorite), AuthorizationKind.Project, OperationCategory.PersonalSettings, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.View),
        new(typeof(RecordProjectOpened), AuthorizationKind.Project, OperationCategory.PersonalSettings, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.View),
        new(typeof(SetSortMode), AuthorizationKind.Project, OperationCategory.PersonalSettings, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.View),
        new(typeof(GetFile), AuthorizationKind.User, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: null),
        new(typeof(ListOwnProjects), AuthorizationKind.User, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: null),
        new(typeof(CreateProject), AuthorizationKind.User, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: null),
        new(typeof(CheckProjectKey), AuthorizationKind.User, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: null),
        new(typeof(GetProject), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: ProjectPermission.View),
        new(typeof(UpdateProject), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageProject),
        new(typeof(CreateProjectTag), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageProject),
        new(typeof(UpdateProjectTag), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageProject),
        new(typeof(DeleteProjectTag), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageProject),
        new(typeof(GetBoard), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: ProjectPermission.View),
        new(typeof(CreateColumn), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageColumns),
        new(typeof(UpdateColumn), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageColumns),
        new(typeof(MoveColumn), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageColumns),
        new(typeof(ListTags), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: ProjectPermission.View),
        new(typeof(CreateTag), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageTags),
        new(typeof(UpdateTag), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageTags),
        new(typeof(GetTask), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: ProjectPermission.View),
        new(typeof(CreateTask), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.CreateTask),
        new(typeof(UpdateTask), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.UpdateTask),
        new(typeof(MoveTask), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.UpdateTask),
        new(typeof(AddTaskAssignee), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.UpdateTask),
        new(typeof(RemoveTaskAssignee), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.UpdateTask),
        new(typeof(AddTaskTag), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.UpdateTask),
        new(typeof(RemoveTaskTag), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.UpdateTask),
        new(typeof(ListMembers), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: ProjectPermission.View),
        new(typeof(ListProjectInvitations), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: ProjectPermission.ManageMembers),
        new(typeof(ListOwnInvitations), AuthorizationKind.User, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: null),
        new(typeof(ListActivity), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: ProjectPermission.ViewActivityLog),
        new(typeof(GetTaskHistory), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: ProjectPermission.ViewActivityLog),

        // The trash (requirements §8.8): deleting moves to it and is project work; what a user sees there follows their permissions.
        new(typeof(DeleteColumn), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageColumns),
        new(typeof(DeleteTask), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.DeleteTask),
        new(typeof(DeleteTag), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageTags),
        new(typeof(GetTrash), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: ProjectPermission.View),
        new(typeof(RestoreTask), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.DeleteTask),
        new(typeof(RestoreColumn), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageColumns),
        new(typeof(RestoreTag), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageTags),

        // Membership: browser only (requirements §6.10). Searching for users to invite is part of inviting.
        new(typeof(SearchInvitees), AuthorizationKind.Project, OperationCategory.Membership, IsCommand: false, DuringSetup: false, Permission: ProjectPermission.ManageMembers),
        new(typeof(InviteMember), AuthorizationKind.Project, OperationCategory.Membership, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageMembers),
        new(typeof(ChangeInvitationRole), AuthorizationKind.Project, OperationCategory.Membership, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageMembers),
        new(typeof(RevokeInvitation), AuthorizationKind.Project, OperationCategory.Membership, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageMembers),
        new(typeof(ChangeMemberRole), AuthorizationKind.Project, OperationCategory.Membership, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageMembers),
        new(typeof(RemoveMember), AuthorizationKind.Project, OperationCategory.Membership, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageMembers),
        new(typeof(LeaveProject), AuthorizationKind.Project, OperationCategory.Membership, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.View),
        new(typeof(AcceptInvitation), AuthorizationKind.User, OperationCategory.Membership, IsCommand: true, DuringSetup: false, Permission: null),
        new(typeof(DeclineInvitation), AuthorizationKind.User, OperationCategory.Membership, IsCommand: true, DuringSetup: false, Permission: null),

        // Destructive and administrative: browser only (requirements §6.10), with re-authentication where §6.4 lists it.
        new(typeof(TransferOwnership), AuthorizationKind.Project, OperationCategory.DestructiveAdministrative, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageProject, Reauthentication: true),
        new(typeof(DeleteProject), AuthorizationKind.Project, OperationCategory.DestructiveAdministrative, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageProject, Reauthentication: true),

        // Permanent deletion from the trash (requirements §8.8).
        new(typeof(PurgeTask), AuthorizationKind.Project, OperationCategory.DestructiveAdministrative, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.PurgeTrash),
        new(typeof(PurgeColumn), AuthorizationKind.Project, OperationCategory.DestructiveAdministrative, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.PurgeTrash),
        new(typeof(PurgeTag), AuthorizationKind.Project, OperationCategory.DestructiveAdministrative, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.PurgeTrash),
        new(typeof(EmptyTrash), AuthorizationKind.Project, OperationCategory.DestructiveAdministrative, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.PurgeTrash),
        new(typeof(ListInvites), AuthorizationKind.System, OperationCategory.ReadOnlyAdministration, IsCommand: false, DuringSetup: false, Permission: null, SystemPermission.ManageInvites),
        new(typeof(CreateInviteLink), AuthorizationKind.System, OperationCategory.DestructiveAdministrative, IsCommand: true, DuringSetup: false, Permission: null, SystemPermission.ManageInvites, Reauthentication: true),
        new(typeof(RevokeInviteLink), AuthorizationKind.System, OperationCategory.DestructiveAdministrative, IsCommand: true, DuringSetup: false, Permission: null, SystemPermission.ManageInvites),
        new(typeof(CleanUpExpiredCredentials), AuthorizationKind.Internal, OperationCategory.Internal, IsCommand: true, DuringSetup: false, Permission: null),
        new(typeof(DeleteOrphanedFiles), AuthorizationKind.Internal, OperationCategory.Internal, IsCommand: true, DuringSetup: false, Permission: null),
        new(typeof(PurgeExpiredTrash), AuthorizationKind.Internal, OperationCategory.Internal, IsCommand: true, DuringSetup: false, Permission: null),
    ];
}

internal sealed record OperationDeclaration(
    Type Request,
    AuthorizationKind Kind,
    OperationCategory Category,
    bool IsCommand,
    bool DuringSetup,
    ProjectPermission? Permission,
    SystemPermission? SystemPermission = null,
    bool Reauthentication = false);
