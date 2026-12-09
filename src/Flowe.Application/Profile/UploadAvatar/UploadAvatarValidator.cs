// SPDX-License-Identifier: AGPL-3.0-or-later

using FluentValidation;

namespace Flowe.Application.Profile.UploadAvatar;

/// <summary>Only the square's numbers; whether it lies within the image is known once the image is read.</summary>
internal sealed class UploadAvatarValidator : AbstractValidator<UploadAvatar>
{
    public UploadAvatarValidator()
    {
        RuleFor(request => request.CropX).GreaterThanOrEqualTo(0);
        RuleFor(request => request.CropY).GreaterThanOrEqualTo(0);
        RuleFor(request => request.CropSize).GreaterThanOrEqualTo(1);
    }
}
