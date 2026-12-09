// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Extensions.Configuration;

namespace Flowe.Infrastructure.Files;

/// <summary>Where the files are: the setting, else the files volume in a container, else the user profile.</summary>
internal static class FilesDirectory
{
    /// <summary>Set to <c>true</c> by Microsoft's .NET container images.</summary>
    private const string RunningInContainerSetting = "DOTNET_RUNNING_IN_CONTAINER";

    public static string Resolve(FileStorageOptions options, IConfiguration configuration) =>
        options.Directory is { Length: > 0 } directory
            ? directory
            : configuration.GetValue<bool>(RunningInContainerSetting)
                ? FileStorageOptions.ContainerDirectory
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Flowe", "files");
}
