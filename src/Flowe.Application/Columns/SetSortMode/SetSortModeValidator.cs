// SPDX-License-Identifier: AGPL-3.0-or-later

using FluentValidation;

namespace Flowe.Application.Columns.SetSortMode;

internal sealed class SetSortModeValidator : AbstractValidator<SetSortMode>
{
    public SetSortModeValidator() => RuleFor(request => request.Mode).IsInEnum();
}
