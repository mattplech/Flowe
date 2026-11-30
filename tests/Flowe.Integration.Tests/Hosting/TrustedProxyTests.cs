// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Api.Transport;
using Flowe.Integration.Tests.TestHost;
using Microsoft.Extensions.Options;

namespace Flowe.Integration.Tests.Hosting;

/// <summary>
/// ADR 0040: <c>X-Forwarded-For</c> and <c>X-Forwarded-Proto</c> are believed only from the
/// proxies in <c>FLOWE_TRUSTED_PROXIES</c>; from anyone else they are ignored, with a warning in
/// the log at most once an hour.
/// </summary>
public sealed class TrustedProxyTests(TrustedProxyFloweApp app, PostgresServer postgres) : IClassFixture<TrustedProxyFloweApp>
{
    private static readonly Uri Status = new("/api/v1/system/status", UriKind.Relative);

    private static readonly Uri PlainHttp = new("http://flowe.test");

    [Fact]
    public async Task Clients_behind_a_trusted_proxy_each_have_their_own_per_IP_limit()
    {
        using var first = Browser(TrustedProxyFloweApp.ProxyInNetwork, forwardedFor: "198.51.100.1");
        for (var attempt = 0; attempt < TrustedProxyFloweApp.AnonymousRequestsPerMinute; attempt++)
        {
            using var allowed = await first.TrySignInAsync("jana", "not the password at all");
            allowed.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
        }

        using var refused = await first.TrySignInAsync("jana", "not the password at all");
        using var second = Browser(TrustedProxyFloweApp.ProxyInNetwork, forwardedFor: "198.51.100.2");
        using var otherClient = await second.TrySignInAsync("jana", "not the password at all");

        refused.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        otherClient.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Forwarded_addresses_from_anyone_else_are_ignored()
    {
        for (var attempt = 0; attempt < TrustedProxyFloweApp.AnonymousRequestsPerMinute; attempt++)
        {
            using var browser = Browser(TrustedProxyFloweApp.Stranger, forwardedFor: $"198.51.100.{10 + attempt}");
            using var allowed = await browser.TrySignInAsync("jana", "not the password at all");
            allowed.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
        }

        using var claimingAnotherClient = Browser(TrustedProxyFloweApp.Stranger, forwardedFor: "198.51.100.99");
        using var refused = await claimingAnotherClient.TrySignInAsync("jana", "not the password at all");

        refused.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task HTTPS_reported_by_a_trusted_proxy_counts_as_HTTPS()
    {
        using var client = app.CreateClient(address: PlainHttp, sender: TrustedProxyFloweApp.SingleProxy);
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "198.51.100.20");
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");

        using var response = await client.GetAsync(Status, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Contains("Strict-Transport-Security").ShouldBeTrue();
    }

    [Fact]
    public async Task HTTPS_claimed_by_anyone_else_is_redirected_like_plain_HTTP()
    {
        using var client = app.CreateClient(address: PlainHttp, sender: TrustedProxyFloweApp.Stranger);
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "198.51.100.21");
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");

        using var response = await client.GetAsync(Status, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.PermanentRedirect);
    }

    [Fact]
    public async Task A_forwarded_address_from_an_untrusted_sender_is_logged_at_most_once_an_hour()
    {
        // Past any warning the other tests caused.
        app.FakeClock.Advance(TimeSpan.FromHours(1));
        app.ProxyWarnings.Clear();

        await SendForwardedAsync(TrustedProxyFloweApp.ProxyInNetwork);
        app.ProxyWarnings.Entries.ShouldBeEmpty();

        await SendForwardedAsync(TrustedProxyFloweApp.Stranger);
        await SendForwardedAsync(TrustedProxyFloweApp.Stranger);
        var warning = app.ProxyWarnings.Entries.ShouldHaveSingleItem();
        warning.Level.ShouldBe(Microsoft.Extensions.Logging.LogLevel.Warning);
        warning.Message.ShouldContain(TrustedProxyFloweApp.Stranger.ToString());
        warning.Message.ShouldContain(TrustedProxiesOptions.Setting);

        app.FakeClock.Advance(TimeSpan.FromHours(1));
        await SendForwardedAsync(TrustedProxyFloweApp.Stranger);
        app.ProxyWarnings.Entries.Count.ShouldBe(2);
    }

    [Fact]
    public async Task The_warning_names_an_IPv4_sender_in_its_usual_form()
    {
        app.FakeClock.Advance(TimeSpan.FromHours(1));
        app.ProxyWarnings.Clear();

        await SendForwardedAsync(TrustedProxyFloweApp.Stranger.MapToIPv6());

        var warning = app.ProxyWarnings.Entries.ShouldHaveSingleItem();
        warning.Message.ShouldContain($"from {TrustedProxyFloweApp.Stranger},");
    }

    [Fact]
    public async Task A_trusted_proxy_in_IPv6_form_is_still_trusted()
    {
        app.FakeClock.Advance(TimeSpan.FromHours(1));
        app.ProxyWarnings.Clear();

        await SendForwardedAsync(TrustedProxyFloweApp.SingleProxy.MapToIPv6());

        app.ProxyWarnings.Entries.ShouldBeEmpty();
    }

    [Fact]
    public async Task Requests_without_a_forwarded_address_cause_no_warning()
    {
        app.FakeClock.Advance(TimeSpan.FromHours(1));
        app.ProxyWarnings.Clear();
        using var client = app.CreateClient(sender: TrustedProxyFloweApp.Stranger);

        using var response = await client.GetAsync(Status, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        app.ProxyWarnings.Entries.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("caddy")]
    [InlineData("10.0.0.0/33")]
    [InlineData("172.31.250.2;10.0.0.1")]
    public async Task The_app_refuses_to_start_with_an_entry_that_is_no_address_or_network(string value)
    {
        var settings = new Dictionary<string, string>(postgres.SettingsFor(await postgres.CreateDatabaseAsync()))
        {
            [TrustedProxiesOptions.Setting] = value,
        };
        await using var factory = new FloweAppFactory(settings);

        var exception = Should.Throw<OptionsValidationException>(factory.StartServer);

        exception.Message.ShouldContain($"'{value}' is neither");
    }

    private Browser Browser(IPAddress sender, string forwardedFor)
    {
        var browser = new Browser(app.CreateClient(sender: sender));
        browser.Http.DefaultRequestHeaders.Add("X-Forwarded-For", forwardedFor);
        return browser;
    }

    private async Task SendForwardedAsync(IPAddress sender)
    {
        using var client = app.CreateClient(sender: sender);
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "198.51.100.30");
        using var response = await client.GetAsync(Status, TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
