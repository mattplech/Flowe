// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.CleanUpExpiredCredentials;
using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Accounts.SignIn;
using Flowe.Application.Accounts.SignOut;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Projects.CheckProjectKey;
using Flowe.Application.Projects.CreateProject;
using Flowe.Application.Projects.ListOwnProjects;
using Flowe.Application.Setup.CompleteSetup;
using Flowe.Application.Setup.GetSystemStatus;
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
        new(typeof(GetSystemStatus), AuthorizationKind.Anonymous, OperationCategory.Anonymous, IsCommand: false, DuringSetup: true),
        new(typeof(CompleteSetup), AuthorizationKind.Anonymous, OperationCategory.Anonymous, IsCommand: true, DuringSetup: true),
        new(typeof(SignIn), AuthorizationKind.Anonymous, OperationCategory.Anonymous, IsCommand: true, DuringSetup: false),
        new(typeof(GetCurrentSession), AuthorizationKind.User, OperationCategory.SignInAndCredentials, IsCommand: false, DuringSetup: false),
        new(typeof(SignOut), AuthorizationKind.User, OperationCategory.SignInAndCredentials, IsCommand: true, DuringSetup: false),
        new(typeof(ListOwnProjects), AuthorizationKind.User, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false),
        new(typeof(CreateProject), AuthorizationKind.User, OperationCategory.ProjectWork, IsCommand: true, DuringSetup: false),
        new(typeof(CheckProjectKey), AuthorizationKind.User, OperationCategory.ProjectWork, IsCommand: false, DuringSetup: false),
        new(typeof(CleanUpExpiredCredentials), AuthorizationKind.Internal, OperationCategory.Internal, IsCommand: true, DuringSetup: false),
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
        IsCommand(declaration.Request).ShouldBe(declaration.IsCommand);
    }

    private static bool IsCommand(Type request) =>
        request.GetInterfaces().Any(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ICommand<>));

    private sealed record OperationDeclaration(
        Type Request,
        AuthorizationKind Kind,
        OperationCategory Category,
        bool IsCommand,
        bool DuringSetup);
}
