// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using Flowe.Application.Files;
using Flowe.Domain.Files;

namespace Flowe.Infrastructure.Files;

/// <summary>
/// Files on the files volume, at <c>{kind}/{id}</c> (ADR 0019). A file is written under a temporary
/// name and then renamed, so a crash never leaves half a file under its real name.
/// </summary>
internal sealed class VolumeFileStorage(string root) : IFileStorage
{
    private const string TemporarySuffix = ".partial";

    public async Task SaveAsync(FileKind kind, Guid id, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        var path = PathOf(kind, id);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + TemporarySuffix;
        await File.WriteAllBytesAsync(temporary, content, cancellationToken);
        File.Move(temporary, path, overwrite: true);
    }

    public Stream? OpenRead(FileKind kind, Guid id)
    {
        try
        {
            return new FileStream(PathOf(kind, id), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 4096, useAsync: true);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    public void Delete(FileKind kind, Guid id)
    {
        var path = PathOf(kind, id);
        File.Delete(path);
        File.Delete(path + TemporarySuffix);
    }

    /// <summary>Half-written files count too, under their own ID, so the orphaned files job removes them.</summary>
    public IReadOnlyList<StoredContent> List(FileKind kind)
    {
        var directory = new DirectoryInfo(DirectoryOf(kind));
        if (!directory.Exists)
        {
            return [];
        }

        return
        [
            .. from file in directory.EnumerateFiles()
               let name = file.Name.EndsWith(TemporarySuffix, StringComparison.Ordinal) ? file.Name[..^TemporarySuffix.Length] : file.Name
               where Guid.TryParseExact(name, "D", out _)
               select new StoredContent(Guid.ParseExact(name, "D"), new DateTimeOffset(file.LastWriteTimeUtc, TimeSpan.Zero)),
        ];
    }

    private string PathOf(FileKind kind, Guid id) => Path.Combine(DirectoryOf(kind), id.ToString("D"));

    private string DirectoryOf(FileKind kind) => Path.Combine(root, JsonNamingPolicy.SnakeCaseLower.ConvertName(kind.ToString()));
}
