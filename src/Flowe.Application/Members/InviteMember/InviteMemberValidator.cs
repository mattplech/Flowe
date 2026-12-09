// SPDX-License-Identifier: AGPL-3.0-or-later

using FluentValidation;

namespace Flowe.Application.Members.InviteMember;

internal sealed class InviteMemberValidator : AbstractValidator<InviteMember>
{
    public InviteMemberValidator() =>
        RuleFor(request => request.Invitation.Role).IsInEnum().OverridePropertyName(nameof(NewInvitation.Role));
}
