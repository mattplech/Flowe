// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Tags;
using FluentValidation;

namespace Flowe.Application.Projects.UpdateProjectTag;

/// <summary>Fields are reported by their names in the request body, the changes.</summary>
internal sealed class UpdateProjectTagValidator : AbstractValidator<UpdateProjectTag>
{
    public UpdateProjectTagValidator()
    {
        RuleFor(request => request.Changes.Name)
            .Configure(rule => rule.PropertyName = nameof(ProjectTagChanges.Name))
            .Satisfies(name => name is null ? null : TagName.Check(name));
        RuleFor(request => request.Changes.Color).IsInEnum().OverridePropertyName(nameof(ProjectTagChanges.Color));
        RuleFor(request => request.Changes.Version)
            .GreaterThan(0)
            .WithErrorCode("out_of_range")
            .WithMessage("A version is 1 or more.")
            .OverridePropertyName(nameof(ProjectTagChanges.Version));
    }
}
