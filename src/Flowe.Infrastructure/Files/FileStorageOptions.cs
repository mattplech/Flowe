// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace Flowe.Infrastructure.Files;

/// <summary>Where files are kept and how large uploads may be (architecture: File storage, Configuration).</summary>
public sealed class FileStorageOptions
{
    /// <summary>The files volume's mount point, created in the image (ADR 0026).</summary>
    public const string ContainerDirectory = "/data/files";

    /// <summary>
    /// Where files are kept. In the container it is the files volume; outside one (<c>dotnet run</c>,
    /// tests) the user profile's local application data, unless set. Tests give each app its own.
    /// </summary>
    [ConfigurationKeyName("FLOWE_FILES_DIRECTORY")]
    public string? Directory { get; init; }

    /// <summary>The largest avatar upload, in megabytes.</summary>
    [ConfigurationKeyName("FLOWE_MAX_AVATAR_SIZE_MB")]
    [Range(1, 50)]
    public int MaxAvatarSizeMb { get; init; } = 5;
}
