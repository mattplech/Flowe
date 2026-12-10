// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Common;
using Flowe.Domain.Users;
using FluentValidation;

namespace Flowe.Application.Accounts.Reauthenticate;

/// <summary>Only what can't be the password at all; anything else is compared with it.</summary>
internal sealed class ReauthenticateValidator : AbstractValidator<Reauthenticate>
{
    public ReauthenticateValidator() =>
        RuleFor(request => request.Password).Satisfies(password =>
            string.IsNullOrEmpty(password) ? FieldErrors.Required
            : Text.Length(password) > PasswordRules.MaxLength ? FieldErrors.TooLong(PasswordRules.MaxLength)
            : null);
}
