// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Integration.Tests.TestHost;

/// <summary>Files of the repository the tests run against, such as the Compose file and its scripts.</summary>
internal static class Repository
{
    public static string Root { get; } = FindRoot();

    public static string PathOf(params string[] parts) => Path.Combine([Root, .. parts]);

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Flowe.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("No Flowe.slnx found above the test binaries.");
    }
}
