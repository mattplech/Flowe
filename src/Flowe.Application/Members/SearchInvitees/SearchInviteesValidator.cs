// SPDX-License-Identifier: AGPL-3.0-or-later

using FluentValidation;

namespace Flowe.Application.Members.SearchInvitees;

internal sealed class SearchInviteesValidator : AbstractValidator<SearchInvitees>
{
    public SearchInviteesValidator() =>
        RuleFor(request => request.Text)
            .Must(text => text.Trim().Length is >= SearchInvitees.TextMinLength and <= SearchInvitees.TextMaxLength)
            .WithErrorCode("length")
            .WithMessage($"Between {SearchInvitees.TextMinLength} and {SearchInvitees.TextMaxLength} characters.");
}
