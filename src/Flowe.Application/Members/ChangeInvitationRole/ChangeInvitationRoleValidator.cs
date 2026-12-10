// SPDX-License-Identifier: AGPL-3.0-or-later

using FluentValidation;

namespace Flowe.Application.Members.ChangeInvitationRole;

internal sealed class ChangeInvitationRoleValidator : AbstractValidator<ChangeInvitationRole>
{
    public ChangeInvitationRoleValidator() =>
        RuleFor(request => request.Change.Role).IsInEnum().OverridePropertyName(nameof(RoleChange.Role));
}
