// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net.Http.Json;
using System.Text.Json;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>Reads the API's Problem Details (architecture: REST API, Errors).</summary>
internal static class Problems
{
    public static async Task<JsonElement> ReadProblemAsync(this HttpResponseMessage response)
    {
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    public static async Task<string?> ReadErrorCodeAsync(this HttpResponseMessage response) =>
        (await response.ReadProblemAsync()).GetProperty("code").GetString();
}
