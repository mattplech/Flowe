// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Flowe.Application.Common.Validation;
using Flowe.Domain.Common;
using Flowe.Domain.Users;
using FluentValidation;

namespace Flowe.Application.Setup.CompleteSetup;

internal sealed class CompleteSetupValidator : AbstractValidator<CompleteSetup>
{
    public CompleteSetupValidator(IPasswordStrength passwordStrength)
    {
        RuleFor(request => request.SetupCode).Satisfies(code => string.IsNullOrWhiteSpace(code) ? FieldErrors.Required : null);
        RuleFor(request => request.Username).Satisfies(Username.Check);
        RuleFor(request => request.DisplayName).Satisfies(DisplayName.Check);
        RuleFor(request => request.Password).Satisfies((request, password) =>
            PasswordRules.Check(password, request.Username)
            ?? (passwordStrength.IsTooWeak(password, [request.Username, request.DisplayName]) ? PasswordRules.TooWeak : null));
        RuleFor(request => request.TimeZone).Satisfies(TimeZoneId.Check);
        RuleFor(request => request.DateFormat).IsInEnum();
        RuleFor(request => request.TimeFormat).IsInEnum();
        RuleFor(request => request.FirstDayOfWeek).IsInEnum();
    }
}
