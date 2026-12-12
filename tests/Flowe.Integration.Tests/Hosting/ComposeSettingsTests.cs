// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Api.Http;
using Flowe.Api.Transport;
using Flowe.Infrastructure.Accounts;
using Flowe.Infrastructure.Files;
using Flowe.Infrastructure.Projects;
using Flowe.Infrastructure.RateLimiting;
using Flowe.Infrastructure.Registration;
using Flowe.Infrastructure.Tasks;
using Flowe.Infrastructure.Work;
using Flowe.Integration.Tests.TestHost;
using Flowe.Web.Logging;

namespace Flowe.Integration.Tests.Hosting;

/// <summary>
/// docker-compose.yml repeats the defaults of the settings it passes to the app, so they work
/// without a .env file. These tests keep the two in step, and check that settings Compose passes
/// empty mean the app's own default.
/// </summary>
public sealed class ComposeSettingsTests(PostgresServer postgres)
{
    public static TheoryData<string, string> Defaults { get; } = new()
    {
        { "FLOWE_RATE_LIMIT_ANONYMOUS_PER_MINUTE", Invariant(new AnonymousRateLimitOptions().PerMinute) },
        { "FLOWE_RATE_LIMIT_WRITES_BURST", Invariant(new RateLimitOptions().WritesBurst) },
        { "FLOWE_RATE_LIMIT_WRITES_PER_SECOND", Invariant(new RateLimitOptions().WritesPerSecond) },
        { "FLOWE_RATE_LIMIT_BOARD_LOADS_PER_MINUTE", Invariant(new RateLimitOptions().BoardLoadsPerMinute) },
        { "FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_MINUTE", Invariant(new RateLimitOptions().ProjectKeyChecksPerMinute) },
        { "FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_DAY", Invariant(new RateLimitOptions().ProjectKeyChecksPerDay) },
        { "FLOWE_RATE_LIMIT_CREDENTIAL_CREATIONS_PER_HOUR", Invariant(new RateLimitOptions().CredentialCreationsPerHour) },
        { "FLOWE_RATE_LIMIT_UPLOADS_PER_MINUTE", Invariant(new RateLimitOptions().UploadsPerMinute) },
        { "FLOWE_RATE_LIMIT_SEARCHES_PER_MINUTE", Invariant(new RateLimitOptions().SearchesPerMinute) },
        { "FLOWE_RATE_LIMIT_LOG_QUERIES_PER_MINUTE", Invariant(new RateLimitOptions().LogQueriesPerMinute) },
        { "FLOWE_MAX_AVATAR_SIZE_MB", Invariant(new FileStorageOptions().MaxAvatarSizeMb) },
        { "FLOWE_WORK_LIMIT_IMAGE_PROCESSING", Invariant(new WorkLimitOptions().ImageProcessing) },
        { "FLOWE_WORK_QUEUE_IMAGE_PROCESSING", Invariant(new WorkLimitOptions().ImageProcessingQueue) },
        { "FLOWE_MAX_OWNED_PROJECTS_PER_USER", Invariant(new ProjectLimitOptions().MaxOwnedProjectsPerUser) },
        { "FLOWE_MAX_TASKS_PER_PROJECT", Invariant(new TaskLimitOptions().MaxTasksPerProject) },
        { "FLOWE_WORK_QUEUE_PASSWORD_HASHING", Invariant(new WorkLimitOptions().PasswordHashingQueue) },
        { "FLOWE_WORK_LIMIT_PASSWORD_HASHING", "" },
        { "FLOWE_PASSWORD_MIN_STRENGTH", Invariant(new PasswordStrengthOptions().MinScore) },
        { "FLOWE_REGISTRATION", new RegistrationOptions().Registration },
        { "FLOWE_SOURCE_URL", "" },
        { TrustedProxiesOptions.Setting, "" },
        { LogFormat.Setting, LogFormat.Default },
    };

    [Theory]
    [MemberData(nameof(Defaults))]
    public void Compose_passes_each_setting_with_the_app_s_default(string variable, string appDefault)
    {
        var compose = File.ReadAllText(Repository.PathOf("docker-compose.yml"));

        compose.ShouldContain($"{variable}: ${{{variable}:-{appDefault}}}");
    }

    [Fact]
    public async Task Settings_that_Compose_passes_empty_mean_the_default()
    {
        var settings = new Dictionary<string, string>(postgres.SettingsFor(await postgres.CreateDatabaseAsync()))
        {
            ["FLOWE_WORK_LIMIT_PASSWORD_HASHING"] = "",
            ["FLOWE_SOURCE_URL"] = "",
        };
        await using var app = new FloweAppFactory(settings);
        using var client = app.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/system/status", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var status = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        status.GetProperty("sourceCodeUrl").GetString().ShouldStartWith("https://github.com/mattplech/Flowe/tree/");
    }

    [Fact]
    public async Task A_configured_source_code_address_replaces_the_public_repository()
    {
        var settings = new Dictionary<string, string>(postgres.SettingsFor(await postgres.CreateDatabaseAsync()))
        {
            ["FLOWE_SOURCE_URL"] = "https://git.example.com/our-flowe",
        };
        await using var app = new FloweAppFactory(settings);
        using var client = app.CreateClient();

        var status = await client.GetFromJsonAsync<JsonElement>("/api/v1/system/status", TestContext.Current.CancellationToken);

        status.GetProperty("sourceCodeUrl").GetString().ShouldBe("https://git.example.com/our-flowe");
        status.GetProperty("changelogUrl").GetString().ShouldBe("https://git.example.com/our-flowe/CHANGELOG.md");
        status.GetProperty("documentationUrl").GetString().ShouldBe("https://git.example.com/our-flowe/docs");
    }

    [Fact]
    public void Caddy_s_fixed_address_stays_out_of_the_range_other_containers_get_and_is_the_one_the_docs_name()
    {
        var https = File.ReadAllText(Repository.PathOf("docker-compose.https.yml"));
        var caddy = IPAddress.Parse(ValueOf(https, "ipv4_address:"));
        var subnet = IPNetwork.Parse(ValueOf(https, "- subnet:"));
        var dynamicRange = IPNetwork.Parse(ValueOf(https, "ip_range:"));

        subnet.Contains(caddy).ShouldBeTrue();
        dynamicRange.Contains(caddy).ShouldBeFalse();
        File.ReadAllText(Repository.PathOf(".env.example")).ShouldContain($"{TrustedProxiesOptions.Setting}={caddy}");
        File.ReadAllText(Repository.PathOf("docs/self-hosting.md")).ShouldContain($"{TrustedProxiesOptions.Setting}={caddy}");
    }

    /// <summary>The value after the first line's key, such as the address in <c>ipv4_address: 172.31.250.2</c>.</summary>
    private static string ValueOf(string yaml, string key) =>
        yaml.Split('\n').Select(line => line.Trim()).First(line => line.StartsWith(key, StringComparison.Ordinal))[key.Length..].Trim();

    private static string Invariant(IFormattable value) => value.ToString(null, CultureInfo.InvariantCulture);
}
