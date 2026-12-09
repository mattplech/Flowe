// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Users;
using FluentValidation;

namespace Flowe.Application.Profile.UpdateProfile;

internal sealed class UpdateProfileValidator : AbstractValidator<UpdateProfile>
{
    public UpdateProfileValidator() =>
        RuleFor(request => request.DisplayName).Satisfies(DisplayName.Check);
}
