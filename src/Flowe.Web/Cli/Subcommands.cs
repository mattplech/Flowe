// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Web.Cli;

/// <summary>The subcommands of the <c>flowe</c> executable (architecture: Deployment and operations).</summary>
internal static class Subcommands
{
    private const int UsageExitCode = 2;

    /// <summary>A first argument that isn't an option names a subcommand. Options such as <c>--urls</c> go to the web host.</summary>
    public static bool IsRequested(string[] args) => args is [var first, ..] && !first.StartsWith('-');

    public static Task<int> RunAsync(string[] args) => args switch
    {
        ["healthcheck"] => HealthCheckCommand.RunAsync(),
        _ => Task.FromResult(PrintUsage()),
    };

    private static int PrintUsage()
    {
        Console.Error.WriteLine("Usage: flowe [healthcheck]");
        return UsageExitCode;
    }
}
