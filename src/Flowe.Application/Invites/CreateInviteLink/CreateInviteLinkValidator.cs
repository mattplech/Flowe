// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Invites;
using FluentValidation;

namespace Flowe.Application.Invites.CreateInviteLink;

internal sealed class CreateInviteLinkValidator : AbstractValidator<CreateInviteLink>
{
    public CreateInviteLinkValidator() =>
        RuleFor(request => request.ExpiresInDays).Satisfies(InviteLinkExpiry.Check);
}
