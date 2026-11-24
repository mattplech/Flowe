// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Reflection;
using Flowe.Application.Setup;
using Microsoft.Extensions.Options;

namespace Flowe.Web.Hosting;

/// <summary>
/// Where the source code of the running version is (architecture: Source code link): the
/// configured address, or else the public repository at the commit the app was built from. The
/// .NET SDK records the commit in the version when it builds from a Git checkout; without one, the
/// link points to the release tag of the app's version.
/// </summary>
internal sealed partial class SourceCodeLink : ISourceCodeLink
{
    public SourceCodeLink(IOptions<SourceCodeOptions> options, ILogger<SourceCodeLink> logger)
    {
        Url = string.IsNullOrWhiteSpace(options.Value.Url) ? FromBuild(logger) : new Uri(options.Value.Url);
    }

    public Uri Url { get; }

    private static Uri FromBuild(ILogger logger)
    {
        var assembly = typeof(SourceCodeLink).Assembly;
        var repository = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attribute => attribute.Key == "RepositoryUrl")?.Value?.TrimEnd('/')
            ?? throw new InvalidOperationException("The build records no RepositoryUrl.");
        if (repository.EndsWith(".git", StringComparison.Ordinal))
        {
            repository = repository[..^4];
        }

        // "0.1.0+<commit>" when built from a Git checkout.
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        var (release, commit) = version.Split('+', 2) is [var number, var revision] ? (number, revision) : (version, null);
        if (commit is not null)
        {
            return new Uri($"{repository}/tree/{commit}");
        }

        LogNoCommit(logger, release);
        return new Uri($"{repository}/tree/v{release}");
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The build doesn't record its commit, so the Source code link points to the release tag v{Release}. Set FLOWE_SOURCE_URL if this installation's source differs.")]
    private static partial void LogNoCommit(ILogger logger, string release);
}
