// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Results;
using Flowe.Application.Common.Work;
using Flowe.Application.Files;
using Flowe.Application.Profile;
using Flowe.Application.Profile.UploadAvatar;
using Flowe.Application.Tests.Fakes;
using Flowe.Application.Users;
using Flowe.Domain.Files;
using Flowe.Domain.Users;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Flowe.Application.Tests.Profile;

/// <summary>Requirements §6.1 and ADR 0019: avatars are checked, cropped and stored before the database is touched.</summary>
public sealed class UploadAvatarTests
{
    private static readonly byte[] Upload = [1, 2, 3, 4];
    private static readonly AvatarImages Processed = new([10, 11], [20]);

    private readonly User _user = TestData.RegisteredUser();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IUserReader _userReader = Substitute.For<IUserReader>();
    private readonly IStoredFileRepository _files = Substitute.For<IStoredFileRepository>();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly IImageProcessor _images = Substitute.For<IImageProcessor>();
    private readonly IWorkLimiter _workLimiter = Substitute.For<IWorkLimiter>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CurrentUser _currentUser;

    public UploadAvatarTests()
    {
        _users.FindAsync(_user.Id, Arg.Any<CancellationToken>()).Returns(_user);
        _currentUser = new CurrentUser(_user.Id, "lena", "Lena Fischer", [], null, UserPreferences.Default.ToContract(_user.TimeZone));
        _userReader.FindCurrentUserAsync(_user.Id, Arg.Any<CancellationToken>()).Returns(_currentUser);
        _images.Identify(Arg.Any<ReadOnlyMemory<byte>>()).Returns(new ImageInfo(800, 600));
        _images.CropAvatar(Arg.Any<ReadOnlyMemory<byte>>(), Arg.Any<AvatarCrop>()).Returns(Processed);
        _workLimiter.RunAsync(WorkKind.ImageProcessing, Arg.Any<Func<Result<AvatarImages>>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<Result<AvatarImages>>>()());
        _files.FindAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns([]);
    }

    [Fact]
    public async Task Stores_both_sizes_and_records_them_on_the_user()
    {
        var result = await HandleAsync(new UploadAvatar(new MemoryStream(Upload), 100, 50, 500));

        result.Value.ShouldBe(_currentUser);
        _images.Received(1).CropAvatar(Arg.Any<ReadOnlyMemory<byte>>(), new AvatarCrop(100, 50, 500));
        await _storage.Received(1).SaveAsync(FileKind.Avatar, _user.AvatarFileId!.Value, Arg.Any<ReadOnlyMemory<byte>>(), Arg.Any<CancellationToken>());
        await _storage.Received(1).SaveAsync(FileKind.Avatar, _user.AvatarThumbnailFileId!.Value, Arg.Any<ReadOnlyMemory<byte>>(), Arg.Any<CancellationToken>());
        _files.Received(1).Add(Arg.Is<StoredFile>(file => file.Id == _user.AvatarFileId && file.Size == 2 && file.ContentType == "image/webp"));
        _files.Received(1).Add(Arg.Is<StoredFile>(file => file.Id == _user.AvatarThumbnailFileId && file.Size == 1));
        await _users.Received(1).LockAsync(_user.Id, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task The_replaced_avatars_records_go_and_their_content_follows_after_the_commit()
    {
        var old = StoredFile.Create(Guid.NewGuid(), FileKind.Avatar, "image/webp", 5, new string('0', 64), _user.Id, TestData.Now);
        var oldThumbnail = StoredFile.Create(Guid.NewGuid(), FileKind.Avatar, "image/webp", 2, new string('1', 64), _user.Id, TestData.Now);
        _user.SetAvatar(old.Id, oldThumbnail.Id);
        _files.FindAsync(Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.SequenceEqual(new[] { old.Id, oldThumbnail.Id })), Arg.Any<CancellationToken>())
            .Returns([old, oldThumbnail]);

        (await HandleAsync(new UploadAvatar(new MemoryStream(Upload), 0, 0, 600))).IsSuccess.ShouldBeTrue();

        _files.Received(1).Remove(old);
        _files.Received(1).Remove(oldThumbnail);
        old.PullEvents().ShouldBe([new StoredFileDeleted(old.Id, FileKind.Avatar)]);
        _storage.DidNotReceive().Delete(FileKind.Avatar, old.Id);
    }

    [Fact]
    public async Task A_file_over_the_limit_is_refused_without_reading_it_whole()
    {
        var result = await HandleAsync(new UploadAvatar(new MemoryStream(new byte[200_000]), 0, 0, 10), maxBytes: 100_000);

        result.Error.FieldErrors!["file"].Single().Code.ShouldBe("too_large");
        _images.DidNotReceiveWithAnyArgs().Identify(default);
    }

    [Fact]
    public async Task An_empty_file_is_refused() =>
        (await HandleAsync(new UploadAvatar(new MemoryStream(), 0, 0, 10))).Error.ShouldBe(ProfileErrors.Empty);

    [Fact]
    public async Task Content_that_isnt_an_accepted_image_is_refused_before_it_queues_for_processing()
    {
        _images.Identify(Arg.Any<ReadOnlyMemory<byte>>()).Returns(ProfileErrors.UnsupportedImage);

        (await HandleAsync(new UploadAvatar(new MemoryStream(Upload), 0, 0, 10))).Error.ShouldBe(ProfileErrors.UnsupportedImage);

        await _workLimiter.DidNotReceiveWithAnyArgs().RunAsync<Result<AvatarImages>>(default, default!, TestContext.Current.CancellationToken);
        await _storage.DidNotReceiveWithAnyArgs().SaveAsync(default, default, default, TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData(301, 0, 500)]
    [InlineData(0, 101, 500)]
    [InlineData(0, 0, 601)]
    public async Task A_square_reaching_outside_the_image_is_refused(int x, int y, int size)
    {
        (await HandleAsync(new UploadAvatar(new MemoryStream(Upload), x, y, size))).Error.ShouldBe(ProfileErrors.CropOutsideImage);

        _images.DidNotReceiveWithAnyArgs().CropAvatar(default, default!);
    }

    [Fact]
    public async Task Files_already_written_are_deleted_when_the_commit_fails()
    {
        _unitOfWork.CommitAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new ServerBusyException("Lock timeout."));

        await Should.ThrowAsync<ServerBusyException>(() => HandleAsync(new UploadAvatar(new MemoryStream(Upload), 0, 0, 600)));

        _storage.Received(1).Delete(FileKind.Avatar, _user.AvatarFileId!.Value);
        _storage.Received(1).Delete(FileKind.Avatar, _user.AvatarThumbnailFileId!.Value);
    }

    private Task<Result<CurrentUser>> HandleAsync(UploadAvatar command, long maxBytes = 5 * 1024 * 1024)
    {
        var actors = Substitute.For<IActorContext>();
        actors.Actor.Returns(TestData.BrowserActor(_user));
        var handler = new UploadAvatarHandler(
            actors, _users, _userReader, _files, _storage, _images, _workLimiter, new FileLimits(maxBytes), _unitOfWork, new FakeTimeProvider(TestData.Now));
        return handler.HandleAsync(command, TestContext.Current.CancellationToken);
    }
}
