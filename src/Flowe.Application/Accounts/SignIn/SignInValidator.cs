// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Common;
using Flowe.Domain.Users;
using FluentValidation;

namespace Flowe.Application.Accounts.SignIn;

/// <summary>
/// Only what can't be a valid sign-in at all: an empty field, or one longer than any username or
/// password can be. Anything else is checked against the account, with the generic error.
/// </summary>
internal sealed class SignInValidator : AbstractValidator<SignIn>
{
    public SignInValidator()
    {
        RuleFor(request => request.Username).Satisfies(username =>
            string.IsNullOrWhiteSpace(username) ? FieldErrors.Required
            : username.Trim().Length > Username.MaxLength ? FieldErrors.TooLong(Username.MaxLength)
            : null);
        RuleFor(request => request.Password).Satisfies(password =>
            string.IsNullOrEmpty(password) ? FieldErrors.Required
            : Text.Length(password) > PasswordRules.MaxLength ? FieldErrors.TooLong(PasswordRules.MaxLength)
            : null);
    }
}
