// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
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
