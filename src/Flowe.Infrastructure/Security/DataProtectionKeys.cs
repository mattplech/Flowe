// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Flowe.Infrastructure.Security;

/// <summary>
/// Where ASP.NET Core Data Protection keeps its keys (architecture: Deployment and operations).
/// In the container they go to the keys volume, so a new container can still read what the old
/// one protected. Outside a container (<c>dotnet run</c>, tests) ASP.NET Core's default location
/// in the user profile is used, which survives restarts too.
/// </summary>
internal static class DataProtectionKeys
{
    /// <summary>The keys volume's mount point, created in the image (ADR 0026).</summary>
    public const string ContainerDirectory = "/data/keys";

    /// <summary>Set to <c>true</c> by Microsoft's .NET container images.</summary>
    private const string RunningInContainerSetting = "DOTNET_RUNNING_IN_CONTAINER";

    /// <summary>
    /// Fixed, so the keys stay valid if the app's content root ever moves; by default it would
    /// be part of what the keys protect.
    /// </summary>
    private const string ApplicationName = "Flowe";

    public static void Add(IServiceCollection services, IConfiguration configuration)
    {
        var dataProtection = services.AddDataProtection().SetApplicationName(ApplicationName);
        if (configuration.GetValue<bool>(RunningInContainerSetting))
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(ContainerDirectory));
        }
    }
}
