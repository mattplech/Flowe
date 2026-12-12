// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Tags;
using FluentValidation;

namespace Flowe.Application.Tags.UpdateTag;

/// <summary>Fields are reported by their names in the request body, the changes.</summary>
internal sealed class UpdateTagValidator : AbstractValidator<UpdateTag>
{
    public UpdateTagValidator()
    {
        RuleFor(request => request.Changes.Name)
            .Configure(rule => rule.PropertyName = nameof(TagChanges.Name))
            .Satisfies(name => name is null ? null : TagName.Check(name));
        RuleFor(request => request.Changes.Color).IsInEnum().OverridePropertyName(nameof(TagChanges.Color));
        RuleFor(request => request.Changes.Version)
            .GreaterThan(0)
            .WithErrorCode("out_of_range")
            .WithMessage("A version is 1 or more.")
            .OverridePropertyName(nameof(TagChanges.Version));
    }
}
