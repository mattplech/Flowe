// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.OpenApi;

/// <summary>Requirements §4.3: the OpenAPI document needs a signed-in user, like the rest of the API.</summary>
public sealed class OpenApiDocumentTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    private static readonly Uri Document = new("/api/v1/openapi.json", UriKind.Relative);

    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Is_refused_without_a_session()
    {
        using var client = app.CreateClient();

        using var response = await client.GetAsync(Document, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await response.ReadErrorCodeAsync()).ShouldBe("auth.unauthenticated");
    }

    [Fact]
    public async Task Is_the_committed_document_for_a_signed_in_user()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);

        var served = await browser.Http.GetStringAsync(Document, TestContext.Current.CancellationToken);

        System.Text.Json.Nodes.JsonNode.DeepEquals(
                System.Text.Json.Nodes.JsonNode.Parse(served),
                System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(Repository.PathOf("web", "openapi", "flowe-v1.json"), TestContext.Current.CancellationToken)))
            .ShouldBeTrue("The served document differs from web/openapi/flowe-v1.json; rebuild Flowe.Web to regenerate it.");
    }
}
