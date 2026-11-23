// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Web.Cli;

/// <summary>
/// <c>flowe healthcheck</c>: Compose's health check. The image has no shell or curl, so the app's
/// own executable asks its health endpoint from inside the container (ADR 0026).
/// </summary>
internal static class HealthCheckCommand
{
    private static readonly Uri HealthEndpoint = new("http://localhost:8080/health");
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public static async Task<int> RunAsync()
    {
        using var client = new HttpClient { Timeout = Timeout };
        try
        {
            using var response = await client.GetAsync(HealthEndpoint);
            return response.IsSuccessStatusCode ? 0 : 1;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return 1;
        }
    }
}
