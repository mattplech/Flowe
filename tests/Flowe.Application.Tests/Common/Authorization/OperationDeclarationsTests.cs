// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Tests.Authorization;
using PipelineDefinition = Flowe.Application.Common.Pipeline.Pipeline;

namespace Flowe.Application.Tests.Common.Authorization;

/// <summary>
/// The code's policies must match the declaration table (layer 2, ADR 0024), and an operation
/// without a row fails the build.
/// </summary>
public sealed class OperationDeclarationsTests
{
    private static readonly PolicyRegistry Policies = PolicyRegistry.FromAssembly(PipelineDefinition.Assembly);

    public static TheoryData<string> Operations { get; } = [.. OperationDeclarations.All.Select(declaration => declaration.Request.Name)];

    [Fact]
    public void Every_operation_in_the_code_has_a_declaration() =>
        Policies.All.Keys.Select(request => request.Name).Order()
            .ShouldBe(OperationDeclarations.All.Select(declaration => declaration.Request.Name).Order());

    [Theory]
    [MemberData(nameof(Operations))]
    public void The_code_declares_what_the_table_says(string operation)
    {
        var declaration = OperationDeclarations.All.Single(row => row.Request.Name == operation);
        var policy = Policies.For(declaration.Request);

        AuthorizationKind.Of(declaration.Request).ShouldBe(declaration.Kind);
        policy.Category.ShouldBe(declaration.Category);
        policy.AvailableDuringSetup.ShouldBe(declaration.DuringSetup);
        policy.Permission.ShouldBe(declaration.Permission);
        policy.SystemPermission.ShouldBe(declaration.SystemPermission);
        policy.RequiresReauthentication.ShouldBe(declaration.Reauthentication);
        IsCommand(declaration.Request).ShouldBe(declaration.IsCommand);
    }

    private static bool IsCommand(Type request) =>
        request.GetInterfaces().Any(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ICommand<>));
}
