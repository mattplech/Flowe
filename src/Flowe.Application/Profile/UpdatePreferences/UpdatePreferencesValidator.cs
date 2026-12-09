// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Users;
using FluentValidation;

namespace Flowe.Application.Profile.UpdatePreferences;

internal sealed class UpdatePreferencesValidator : AbstractValidator<UpdatePreferences>
{
    public UpdatePreferencesValidator()
    {
        RuleFor(request => request.TimeZone).Satisfies(zone => zone is null ? null : TimeZoneId.Check(zone));
        RuleFor(request => request.DateFormat).IsInEnum();
        RuleFor(request => request.TimeFormat).IsInEnum();
        RuleFor(request => request.FirstDayOfWeek).IsInEnum();
    }
}
