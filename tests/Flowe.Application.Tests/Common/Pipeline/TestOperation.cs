// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;
using Flowe.Domain.Users;
using FluentValidation;

namespace Flowe.Application.Tests.Common.Pipeline;

/// <summary>An operation that exists only for the pipeline's tests.</summary>
public sealed record TestCommand(string Name, string OtherField) : ICommand<string>, IUserRequest;

internal sealed class TestCommandHandler : ICommandHandler<TestCommand, string>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.PersonalSettings);

    public Task<Result<string>> HandleAsync(TestCommand command, CancellationToken cancellationToken) =>
        Task.FromResult<Result<string>>("handled");
}

internal sealed class TestCommandValidator : AbstractValidator<TestCommand>
{
    public TestCommandValidator()
    {
        RuleFor(command => command.Name).NotEmpty().WithErrorCode("required").WithMessage("Required.");
        RuleFor(command => command.OtherField).MaximumLength(3).WithErrorCode("too_long").WithMessage("At most 3 characters.");
    }
}

/// <summary>A project operation that exists only for the pipeline's tests.</summary>
public sealed record TestProjectCommand(string ProjectKey) : ICommand<string>, IProjectRequest
{
    public ProjectLocator Project { get; } = ProjectLocator.Parse(ProjectKey);
}

internal sealed class TestProjectCommandHandler : ICommandHandler<TestProjectCommand, string>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.Project(ProjectPermission.ManageColumns, OperationCategory.ProjectWork);

    public Task<Result<string>> HandleAsync(TestProjectCommand command, CancellationToken cancellationToken) =>
        Task.FromResult<Result<string>>("handled");
}

/// <summary>A read-only system operation that exists only for the pipeline's tests.</summary>
public sealed record TestSystemQuery : IQuery<string>, ISystemRequest;

internal sealed class TestSystemQueryHandler : IQueryHandler<TestSystemQuery, string>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.System(SystemPermission.ManageInvites, OperationCategory.ReadOnlyAdministration).AuditedAs("test.listed");

    public Task<Result<string>> HandleAsync(TestSystemQuery query, CancellationToken cancellationToken) =>
        Task.FromResult<Result<string>>("handled");
}

/// <summary>A system operation needing re-authentication, which exists only for the pipeline's tests.</summary>
public sealed record TestSystemCommand : ICommand<string>, ISystemRequest;

internal sealed class TestSystemCommandHandler : ICommandHandler<TestSystemCommand, string>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.System(SystemPermission.ManageInvites, OperationCategory.DestructiveAdministrative).WithReauthentication();

    public Task<Result<string>> HandleAsync(TestSystemCommand command, CancellationToken cancellationToken) =>
        Task.FromResult<Result<string>>("handled");
}
