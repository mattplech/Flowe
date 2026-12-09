// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Members.ChangeInvitationRole;
using FluentValidation;

namespace Flowe.Application.Members.ChangeMemberRole;

internal sealed class ChangeMemberRoleValidator : AbstractValidator<ChangeMemberRole>
{
    public ChangeMemberRoleValidator() =>
        RuleFor(request => request.Change.Role).IsInEnum().OverridePropertyName(nameof(RoleChange.Role));
}
