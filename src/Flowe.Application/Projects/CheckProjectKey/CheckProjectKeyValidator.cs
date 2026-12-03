// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Common;
using Flowe.Domain.Projects;
using FluentValidation;

namespace Flowe.Application.Projects.CheckProjectKey;

internal sealed class CheckProjectKeyValidator : AbstractValidator<CheckProjectKey>
{
    public static DomainError KeyOrName { get; } = new("key_or_name", "Give either a key or a project name.");

    public CheckProjectKeyValidator()
    {
        RuleFor(request => request.Key).Satisfies((request, key) =>
            (key is null) == (request.Name is null) ? KeyOrName
            : key is null ? null
            : ProjectKey.Check(key));
        RuleFor(request => request.Name).Satisfies(name => name is null ? null : ProjectName.Check(name));
    }
}
