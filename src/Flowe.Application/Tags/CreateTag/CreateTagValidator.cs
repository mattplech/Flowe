// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Tags;
using FluentValidation;

namespace Flowe.Application.Tags.CreateTag;

/// <summary>Fields are reported by their names in the request body, the new tag.</summary>
internal sealed class CreateTagValidator : AbstractValidator<CreateTag>
{
    public CreateTagValidator()
    {
        RuleFor(request => request.Tag.Name)
            .Configure(rule => rule.PropertyName = nameof(NewTag.Name))
            .Satisfies(TagName.Check);
        RuleFor(request => request.Tag.Color).IsInEnum().OverridePropertyName(nameof(NewTag.Color));
    }
}
