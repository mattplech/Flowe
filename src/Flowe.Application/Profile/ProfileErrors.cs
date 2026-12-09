// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Flowe.Application.Common.Results;
using Flowe.Application.Files;

namespace Flowe.Application.Profile;

/// <summary>Why an avatar upload was refused, reported on the field it concerns (requirements §6.1).</summary>
public static class ProfileErrors
{
    public static Error UnsupportedImage { get; } =
        Errors.Validation("file", new FieldError("unsupported_type", "This file isn't a JPEG, PNG or WebP image. Choose another one."));

    public static Error TooManyPixels { get; } = Errors.Validation(
        "file",
        new FieldError("too_many_pixels", $"This image has more than {FileLimits.MaxImagePixels / 1_000_000} megapixels. Choose a smaller one."));

    public static Error CropOutsideImage { get; } =
        Errors.Validation("crop", new FieldError("outside_image", "The chosen square must lie within the image."));

    public static Error TooLarge(long maxBytes) => Errors.Validation(
        "file",
        new FieldError(
            "too_large",
            string.Create(CultureInfo.InvariantCulture, $"This file is larger than {maxBytes / (1024.0 * 1024.0):0.#} MB. Choose a smaller one.")));

    public static Error Empty { get; } =
        Errors.Validation("file", new FieldError("required", "Choose an image."));
}
