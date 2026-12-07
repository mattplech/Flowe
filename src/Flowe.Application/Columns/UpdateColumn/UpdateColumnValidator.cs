// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Columns;
using FluentValidation;

namespace Flowe.Application.Columns.UpdateColumn;

/// <summary>Fields are reported by their names in the request body, the changes.</summary>
internal sealed class UpdateColumnValidator : AbstractValidator<UpdateColumn>
{
    public UpdateColumnValidator()
    {
        RuleFor(request => request.Changes.Name)
            .Configure(rule => rule.PropertyName = nameof(ColumnChanges.Name))
            .Satisfies(name => name is null ? null : ColumnName.Check(name));
        RuleFor(request => request.Changes.Color).IsInEnum().OverridePropertyName(nameof(ColumnChanges.Color));
        RuleFor(request => request.Changes.Version)
            .GreaterThan(0)
            .WithErrorCode("out_of_range")
            .WithMessage("A version is 1 or more.")
            .OverridePropertyName(nameof(ColumnChanges.Version));
    }
}
