// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Common.Requests;

namespace Flowe.Application.Profile.UploadAvatar;

/// <summary>
/// Gives the user a new avatar (requirements §6.1): a JPEG, PNG or WebP image and the square of it
/// the user chose, in the image's pixels. The server cuts the square out of the original and stores
/// it as WebP at 256 and 64 pixels (ADR 0019); the avatar it replaces is deleted.
/// </summary>
/// <param name="Content">The uploaded file, read once.</param>
/// <param name="CropX">The square's left edge.</param>
/// <param name="CropY">The square's top edge.</param>
/// <param name="CropSize">The square's side.</param>
public sealed record UploadAvatar(Stream Content, int CropX, int CropY, int CropSize) : ICommand<CurrentUser>, IUserRequest
{
    /// <summary>Keeps the stream out of anything that prints the request.</summary>
    public override string ToString() =>
        $"{nameof(UploadAvatar)} {{ {nameof(CropX)} = {CropX}, {nameof(CropY)} = {CropY}, {nameof(CropSize)} = {CropSize} }}";
}
