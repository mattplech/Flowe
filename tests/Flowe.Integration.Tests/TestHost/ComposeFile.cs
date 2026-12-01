// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.RegularExpressions;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>Reads the repository's <c>docker-compose.yml</c>, the one place its images are named.</summary>
internal static partial class ComposeFile
{
    public static string Path { get; } = Repository.PathOf("docker-compose.yml");

    /// <summary>
    /// The <c>image:</c> of a service, written as a plain value on its own line directly under the
    /// service. Anything else (a variable, an anchor, an override file) fails with a clear message
    /// rather than starting the tests on an unexpected image.
    /// </summary>
    public static string ImageOf(string service)
    {
        var inService = false;
        foreach (var line in File.ReadLines(Path))
        {
            if (ServiceLine().Match(line) is { Success: true } header)
            {
                inService = header.Groups["name"].Value == service;
            }
            else if (inService && ImageLine().Match(line) is { Success: true } image)
            {
                return image.Groups["image"].Value;
            }
        }

        throw new InvalidOperationException(
            $"No plain 'image:' line found for the service '{service}' in {Path}.");
    }

    // Services are indented by two spaces under "services:", their keys by four.
    [GeneratedRegex(@"^  (?<name>[A-Za-z0-9_.-]+):\s*$")]
    private static partial Regex ServiceLine();

    [GeneratedRegex(@"^    image:\s*(?<image>[^\s$#]+)\s*$")]
    private static partial Regex ImageLine();
}
