// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.CleanUpExpiredCredentials;
using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Accounts.SignIn;
using Flowe.Application.Accounts.SignOut;
using Flowe.Application.Boards.GetBoard;
using Flowe.Application.Columns.CreateColumn;
using Flowe.Application.Columns.DeleteColumn;
using Flowe.Application.Columns.MoveColumn;
using Flowe.Application.Columns.UpdateColumn;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Projects.CheckProjectKey;
using Flowe.Application.Projects.CreateProject;
using Flowe.Application.Projects.ListOwnProjects;
using Flowe.Application.Setup.CompleteSetup;
using Flowe.Application.Setup.GetSystemStatus;
using Flowe.Application.Tasks.CreateTask;
using Flowe.Application.Tasks.DeleteTask;
using Flowe.Application.Tasks.GetTask;
using Flowe.Application.Tasks.MoveTask;
using Flowe.Application.Tasks.UpdateTask;
using Flowe.Domain.Projects;
using PipelineDefinition = Flowe.Application.Common.Pipeline.Pipeline;

namespace Flowe.Application.Tests.Common.Authorization;

/// <summary>
/// Layer 2 of the authorization tests (ADR 0024): one hand-written row per operation, the
/// architecture's operation table in test form. The code's policies must match it, and an
/// operation without a row fails the build. Reviewers compare the rows with the architecture.
/// </summary>
public sealed class OperationDeclarationsTests
{
    private static readonly OperationDeclaration[] Declarations =
    [
        new(typeof(GetSystemStatus), AuthorizationKind.Anonymous, OperationCategory.Anonymous, IsCommand: false, DuringSetup: true, Permission: null),
        new(typeof(CompleteSetup), AuthorizationKind.Anonymous, OperationCategory.Anonymous, IsCommand: true, DuringSetup: true, Permission: null),
        new(typeof(SignIn), AuthorizationKind.Anonymous, OperationCategory.Anonymous, IsCommand: true, DuringSetup: false, Permission: null),
        new(typeof(GetCurrentSession), AuthorizationKind.User, OperationCategory.SignInAndCredentials, IsCommand: false, DuringSetup: false, Permission: null),
        new(typeof(SignOut), AuthorizationKind.User, OperationCategory.SignInAndCredentials, IsCommand: true, DuringSetup: false, Permission: null),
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
        new(typeof(CleanUpExpiredCredentials), AuthorizationKind.Internal, OperationCategory.Internal, IsCommand: true, DuringSetup: false, Permission: null),
    ];

    private static readonly PolicyRegistry Policies = PolicyRegistry.FromAssembly(PipelineDefinition.Assembly);

    public static TheoryData<string> Operations { get; } = [.. Declarations.Select(declaration => declaration.Request.Name)];

    [Fact]
    public void Every_operation_in_the_code_has_a_declaration() =>
        Policies.All.Keys.Select(request => request.Name).Order()
            .ShouldBe(Declarations.Select(declaration => declaration.Request.Name).Order());

    [Theory]
    [MemberData(nameof(Operations))]
    public void The_code_declares_what_the_table_says(string operation)
    {
        var declaration = Declarations.Single(row => row.Request.Name == operation);
        var policy = Policies.For(declaration.Request);

        AuthorizationKind.Of(declaration.Request).ShouldBe(declaration.Kind);
        policy.Category.ShouldBe(declaration.Category);
        policy.AvailableDuringSetup.ShouldBe(declaration.DuringSetup);
        policy.Permission.ShouldBe(declaration.Permission);
        IsCommand(declaration.Request).ShouldBe(declaration.IsCommand);
    }

    private static bool IsCommand(Type request) =>
        request.GetInterfaces().Any(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ICommand<>));

    private sealed record OperationDeclaration(
        Type Request,
        AuthorizationKind Kind,
        OperationCategory Category,
        bool IsCommand,
        bool DuringSetup,
        ProjectPermission? Permission);
}
