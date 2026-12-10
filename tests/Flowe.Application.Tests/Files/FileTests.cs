// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Results;
using Flowe.Application.Files;
using Flowe.Application.Files.DeleteOrphanedFiles;
using Flowe.Application.Files.GetFile;
using Flowe.Application.Tests.Fakes;
using Flowe.Domain.Files;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Flowe.Application.Tests.Files;

/// <summary>Architecture: File storage. Downloads and the orphaned files job.</summary>
public sealed class FileTests
{
    private readonly IFileReader _reader = Substitute.For<IFileReader>();
    private readonly IStoredFileRepository _files = Substitute.For<IStoredFileRepository>();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();

    [Fact]
    public async Task An_avatar_is_served_for_good()
    {
        var id = Guid.NewGuid();
        using var content = new MemoryStream([1, 2, 3]);
        _reader.FindAsync(id, Arg.Any<CancellationToken>()).Returns(new FileRecord(id, FileKind.Avatar, "image/webp", 3));
        _storage.OpenRead(FileKind.Avatar, id).Returns(content);

        var result = await new GetFileHandler(_reader, _storage).HandleAsync(new GetFile(id), TestContext.Current.CancellationToken);

        result.Value.ShouldBe(new FileDownload(content, "image/webp", 3, Immutable: true));
    }

    [Fact]
    public async Task A_file_without_a_record_or_without_content_isnt_found()
    {
        var recorded = Guid.NewGuid();
        _reader.FindAsync(recorded, Arg.Any<CancellationToken>()).Returns(new FileRecord(recorded, FileKind.Avatar, "image/webp", 3));
        var handler = new GetFileHandler(_reader, _storage);

        (await handler.HandleAsync(new GetFile(Guid.NewGuid()), TestContext.Current.CancellationToken)).Error.ShouldBe(Errors.FileNotFound);
        (await handler.HandleAsync(new GetFile(recorded), TestContext.Current.CancellationToken)).Error.ShouldBe(Errors.FileNotFound);
    }

    [Fact]
    public async Task The_orphaned_files_job_deletes_only_unrecorded_files_older_than_a_day()
    {
        var (recorded, orphan, young) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        _storage.List(FileKind.Avatar).Returns(
        [
            new StoredContent(recorded, TestData.Now.AddDays(-3)),
            new StoredContent(orphan, TestData.Now.AddHours(-25)),
            new StoredContent(young, TestData.Now.AddHours(-23)),
        ]);
        _files.FindRecordedAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<IReadOnlyCollection<Guid>>().Where(id => id == recorded).ToHashSet());

        var result = await new DeleteOrphanedFilesHandler(_files, _storage, new FakeTimeProvider(TestData.Now))
            .HandleAsync(new DeleteOrphanedFiles(), TestContext.Current.CancellationToken);

        result.Value.DeletedFiles.ShouldBe(1);
        _storage.Received(1).Delete(FileKind.Avatar, orphan);
        _storage.DidNotReceive().Delete(FileKind.Avatar, recorded);
        _storage.DidNotReceive().Delete(FileKind.Avatar, young);
    }
}
