// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Files;

namespace Flowe.Domain.Tests.Files;

/// <summary>ADR 0019: a file's content is deleted only once the removal of its record has committed.</summary>
public sealed class StoredFileTests
{
    [Fact]
    public void Deleting_a_file_records_that_its_content_must_go()
    {
        var file = StoredFile.Create(Guid.NewGuid(), FileKind.Avatar, "image/webp", 1234, new string('a', 64), Guid.NewGuid(), TestData.Now);

        file.Delete();

        file.PullEvents().ShouldBe([new StoredFileDeleted(file.Id, FileKind.Avatar)]);
    }
}
