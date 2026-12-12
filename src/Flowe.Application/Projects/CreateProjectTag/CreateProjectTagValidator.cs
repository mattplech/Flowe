// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Tags;
using FluentValidation;

namespace Flowe.Application.Projects.CreateProjectTag;

/// <summary>Fields are reported by their names in the request body, the new project tag.</summary>
internal sealed class CreateProjectTagValidator : AbstractValidator<CreateProjectTag>
{
    public CreateProjectTagValidator()
    {
        RuleFor(request => request.Tag.Name)
            .Configure(rule => rule.PropertyName = nameof(NewProjectTagInput.Name))
            .Satisfies(TagName.Check);
        RuleFor(request => request.Tag.Color).IsInEnum().OverridePropertyName(nameof(NewProjectTagInput.Color));
    }
}
