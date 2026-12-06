// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Boards;

/// <summary>
/// Architecture, Limits: a project has at most 100 columns. A class of its own, because adding
/// them uses most of a user's write allowance, which other tests of a class would then lack.
/// </summary>
public sealed class ColumnLimitTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task A_project_has_at_most_100_columns()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);
        await browser.CreateProjectAsync("Full Board", "FULL");
        for (var count = 3; count < 100; count++)
        {
            await browser.AddColumnAsync("FULL");
        }

        using var response = await browser.TryAddColumnAsync("FULL");

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.ReadErrorCodeAsync()).ShouldBe("column.limit_reached");
        var columns = (await browser.ReadBoardAsync("FULL")).GetProperty("columns");
        columns.GetArrayLength().ShouldBe(100);
        columns[99].GetProperty("isDone").GetBoolean().ShouldBeTrue();
    }
}
