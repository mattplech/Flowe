// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Tests.Common.Authorization;

public sealed class PolicyRegistryTests
{
    [Fact]
    public void Refuses_a_policy_that_does_not_fit_the_request_kind() =>
        Should.Throw<InvalidOperationException>(() => PolicyRegistry.FromTypes([typeof(MisdeclaredHandler)]))
            .Message.ShouldContain("don't fit");

    [Fact]
    public void Project_requests_and_only_they_name_a_project_permission()
    {
        Should.Throw<InvalidOperationException>(() => PolicyRegistry.FromTypes([typeof(ProjectWithoutPermissionHandler)]))
            .Message.ShouldContain("don't fit");
        Should.Throw<InvalidOperationException>(() => PolicyRegistry.FromTypes([typeof(UserWithPermissionHandler)]))
            .Message.ShouldContain("don't fit");
    }

    [Fact]
    public void Never_runs_a_request_whose_handler_declares_no_policy() =>
        Should.Throw<InvalidOperationException>(() => PolicyRegistry.FromTypes([typeof(UndeclaredHandler)]).For(typeof(Undeclared)))
            .Message.ShouldContain("declares no policy");

    internal sealed record Misdeclared : IQuery<Unit>, IAnonymousRequest;

    internal sealed record Undeclared : IQuery<Unit>, IUserRequest;

    internal sealed record ProjectWithoutPermission(string Key) : IQuery<Unit>, IProjectRequest
    {
        public ProjectLocator Project => ProjectLocator.Parse(Key);
    }

    internal sealed record UserWithPermission : IQuery<Unit>, IUserRequest;

    private sealed class ProjectWithoutPermissionHandler : IQueryHandler<ProjectWithoutPermission, Unit>, IHasPolicy
    {
        public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.ProjectWork);

        public Task<Result<Unit>> HandleAsync(ProjectWithoutPermission query, CancellationToken cancellationToken) =>
            Task.FromResult<Result<Unit>>(Unit.Value);
    }

    private sealed class UserWithPermissionHandler : IQueryHandler<UserWithPermission, Unit>, IHasPolicy
    {
        public static OperationPolicy Policy { get; } = OperationPolicy.Project(ProjectPermission.View, OperationCategory.ProjectWork);

        public Task<Result<Unit>> HandleAsync(UserWithPermission query, CancellationToken cancellationToken) =>
            Task.FromResult<Result<Unit>>(Unit.Value);
    }

    private sealed class MisdeclaredHandler : IQueryHandler<Misdeclared, Unit>, IHasPolicy
    {
        public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.ProjectWork);

        public Task<Result<Unit>> HandleAsync(Misdeclared query, CancellationToken cancellationToken) =>
            Task.FromResult<Result<Unit>>(Unit.Value);
    }

    private sealed class UndeclaredHandler : IQueryHandler<Undeclared, Unit>
    {
        public Task<Result<Unit>> HandleAsync(Undeclared query, CancellationToken cancellationToken) =>
            Task.FromResult<Result<Unit>>(Unit.Value);
    }
}
