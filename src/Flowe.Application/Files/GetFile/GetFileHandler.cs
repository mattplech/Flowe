// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Files;

namespace Flowe.Application.Files.GetFile;

internal sealed class GetFileHandler(IFileReader fileReader, IFileStorage storage) : IQueryHandler<GetFile, FileDownload>, IHasPolicy
{
    /// <summary>Avatars appear wherever people do, so downloading one is project and board work.</summary>
    public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.ProjectWork);

    public async Task<Result<FileDownload>> HandleAsync(GetFile query, CancellationToken cancellationToken)
    {
        // Any signed-in user may see any avatar; other kinds will check what they belong to.
        if (await fileReader.FindAsync(query.Id, cancellationToken) is not { Kind: FileKind.Avatar } file
            || storage.OpenRead(file.Kind, file.Id) is not { } content)
        {
            return Errors.FileNotFound;
        }

        return new FileDownload(content, file.ContentType, file.Size, Immutable: true);
    }
}
