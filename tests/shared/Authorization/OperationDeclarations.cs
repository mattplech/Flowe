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
using Flowe.Application.Columns.UpdateColumn;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Files.DeleteOrphanedFiles;
using Flowe.Application.Files.GetFile;
using Flowe.Application.Invites.CreateInviteLink;
using Flowe.Application.Invites.ListInvites;
using Flowe.Application.Invites.RevokeInviteLink;
using Flowe.Application.Profile.RemoveAvatar;
using Flowe.Application.Profile.UpdatePreferences;
using Flowe.Application.Profile.UpdateProfile;
using Flowe.Application.Profile.UploadAvatar;
using Flowe.Application.Projects.CheckProjectKey;
using Flowe.Application.Projects.CreateProject;
using Flowe.Application.Projects.ListOwnProjects;
using Flowe.Application.Registration.CheckInviteLink;
using Flowe.Application.Registration.Register;
using Flowe.Application.Setup.CompleteSetup;
using Flowe.Application.Setup.GetSystemStatus;
using Flowe.Application.Tasks.CreateTask;
using Flowe.Application.Tasks.DeleteTask;
using Flowe.Application.Tasks.GetTask;
using Flowe.Application.Tasks.MoveTask;
using Flowe.Application.Tasks.UpdateTask;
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
        new(typeof(GetFile), AuthorizationKind.User, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: null),
        new(typeof(ListOwnProjects), AuthorizationKind.User, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: null),
        new(typeof(CreateProject), AuthorizationKind.User, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: null),
        new(typeof(CheckProjectKey), AuthorizationKind.User, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: null),
        new(typeof(GetBoard), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: ProjectPermission.View),
        new(typeof(CreateColumn), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageColumns),
        new(typeof(UpdateColumn), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageColumns),
        new(typeof(MoveColumn), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageColumns),
        new(typeof(GetTask), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false, Permission: ProjectPermission.View),
        new(typeof(CreateTask), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.CreateTask),
        new(typeof(UpdateTask), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.UpdateTask),
        new(typeof(MoveTask), AuthorizationKind.Project, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.UpdateTask),

        // Destructive until the trash exists (architecture: Operation categories).
        new(typeof(DeleteColumn), AuthorizationKind.Project, OperationCategory.DestructiveAdministrative, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.ManageColumns),
        new(typeof(DeleteTask), AuthorizationKind.Project, OperationCategory.DestructiveAdministrative, IsCommand: true, DuringSetup: false, Permission: ProjectPermission.DeleteTask),
        new(typeof(ListInvites), AuthorizationKind.System, OperationCategory.ReadOnlyAdministration, IsCommand: false, DuringSetup: false, Permission: null, SystemPermission.ManageInvites),
        new(typeof(CreateInviteLink), AuthorizationKind.System, OperationCategory.DestructiveAdministrative, IsCommand: true, DuringSetup: false, Permission: null, SystemPermission.ManageInvites, Reauthentication: true),
        new(typeof(RevokeInviteLink), AuthorizationKind.System, OperationCategory.DestructiveAdministrative, IsCommand: true, DuringSetup: false, Permission: null, SystemPermission.ManageInvites),
        new(typeof(CleanUpExpiredCredentials), AuthorizationKind.Internal, OperationCategory.Internal, IsCommand: true, DuringSetup: false, Permission: null),
        new(typeof(DeleteOrphanedFiles), AuthorizationKind.Internal, OperationCategory.Internal, IsCommand: true, DuringSetup: false, Permission: null),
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
