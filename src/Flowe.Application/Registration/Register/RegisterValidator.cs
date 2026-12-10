// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Flowe.Application.Common.Validation;
using Flowe.Domain.Users;
using FluentValidation;

namespace Flowe.Application.Registration.Register;

/// <summary>The same rules as setup's account (requirements §6.1).</summary>
internal sealed class RegisterValidator : AbstractValidator<Register>
{
    public RegisterValidator(IPasswordStrength passwordStrength)
    {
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
