// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Security.Cryptography;
using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Common.Work;
using Flowe.Application.Files;
using Flowe.Application.Users;
using Flowe.Domain.Files;

namespace Flowe.Application.Profile.UploadAvatar;

/// <summary>
/// Does its file work before it touches the database (architecture: File storage): the image is
/// checked, processed and written first, so processing never holds a connection or a lock. Only
/// then is the user's row locked and the files recorded; if that fails, the files are deleted again.
/// </summary>
internal sealed class UploadAvatarHandler(
    IActorContext actorContext,
    IUserRepository users,
    IUserReader userReader,
    IStoredFileRepository files,
    IFileStorage storage,
    IImageProcessor images,
    IWorkLimiter workLimiter,
    FileLimits limits,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<UploadAvatar, CurrentUser>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.User(OperationCategory.PersonalSettings).WithRateLimits(RateLimitClass.Uploads);

    public async Task<Result<CurrentUser>> HandleAsync(UploadAvatar command, CancellationToken cancellationToken)
    {
        var userId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Uploading an avatar needs a signed-in user.");

        var content = await ReadAtMostAsync(command.Content, limits.MaxAvatarBytes, cancellationToken);
        if (content is null)
        {
            return ProfileErrors.TooLarge(limits.MaxAvatarBytes);
        }

        if (content.Length == 0)
        {
            return ProfileErrors.Empty;
        }

        // The header alone refuses most bad uploads cheaply, before they queue for processing.
        var identified = images.Identify(content);
        if (!identified.IsSuccess)
        {
            return identified.Error;
        }

        var image = identified.Value;
        if ((long)command.CropX + command.CropSize > image.Width || (long)command.CropY + command.CropSize > image.Height)
        {
            return ProfileErrors.CropOutsideImage;
        }

        var crop = new AvatarCrop(command.CropX, command.CropY, command.CropSize);
        var processed = await workLimiter.RunAsync(WorkKind.ImageProcessing, () => images.CropAvatar(content, crop), cancellationToken);
        if (!processed.IsSuccess)
        {
            return processed.Error;
        }

        var now = timeProvider.GetUtcNow();
        var large = Record(processed.Value.Large, userId, now);
        var small = Record(processed.Value.Small, userId, now);
        await storage.SaveAsync(FileKind.Avatar, large.Id, processed.Value.Large, cancellationToken);
        try
        {
            await storage.SaveAsync(FileKind.Avatar, small.Id, processed.Value.Small, cancellationToken);

            // Locked, so two uploads at once can't both keep the avatar they replace.
            await users.LockAsync(userId, cancellationToken);
            var user = await users.FindAsync(userId, cancellationToken)
                ?? throw new InvalidOperationException("The signed-in user exists.");
            files.Add(large);
            files.Add(small);
            foreach (var replaced in await files.FindAsync(user.SetAvatar(large.Id, small.Id), cancellationToken))
            {
                replaced.Delete();
                files.Remove(replaced);
            }

            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            storage.Delete(FileKind.Avatar, large.Id);
            storage.Delete(FileKind.Avatar, small.Id);
            throw;
        }

        return await userReader.CurrentUserAsync(userId, cancellationToken);
    }

    private static StoredFile Record(byte[] content, Guid userId, DateTimeOffset now) =>
        StoredFile.Create(
            Guid.CreateVersion7(now),
            FileKind.Avatar,
            AvatarImages.ContentType,
            content.Length,
            Convert.ToHexStringLower(SHA256.HashData(content)),
            userId,
            now);

    /// <summary>The whole stream, or none if it is longer than the limit; a longer upload is never read further.</summary>
    private static async Task<byte[]?> ReadAtMostAsync(Stream stream, long maxBytes, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81_920];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > maxBytes)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }
}
