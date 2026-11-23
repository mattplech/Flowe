// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Infrastructure.Persistence;
using Flowe.Integration.Tests.TestHost;
using Npgsql;

namespace Flowe.Integration.Tests.Hosting;

/// <summary>The development password of the database owner works only for a local public URL (ADR 0033).</summary>
public sealed class DefaultPasswordTests(PostgresServer postgres)
{
    [Fact]
    public void Compose_uses_the_password_the_app_knows_as_the_development_password()
    {
        var compose = File.ReadAllText(Repository.PathOf("docker-compose.yml"));

        compose.ShouldContain($"FLOWE_DB_PASSWORD: ${{FLOWE_DB_PASSWORD:-{DatabaseOptions.DevelopmentPassword}}}");
    }

    [Theory]
    [InlineData("https://flowe.example.com")]
    [InlineData("http://192.168.1.20:8080")]
    public void The_app_refuses_to_start_with_the_development_password_for_a_public_address(string publicUrl)
    {
        using var app = new FloweAppFactory(SettingsWithDevelopmentPassword(publicUrl));

        var exception = Should.Throw<InvalidOperationException>(app.StartServer);

        exception.Message.ShouldContain("FLOWE_DB_PASSWORD is still the development password");
    }

    [Theory]
    [InlineData("http://localhost:8080")]
    [InlineData("http://127.0.0.1:8080")]
    public void The_app_accepts_the_development_password_for_a_local_address(string publicUrl)
    {
        using var app = new FloweAppFactory(SettingsWithDevelopmentPassword(publicUrl));

        // The test database's owner has another password, so getting as far as the database's
        // refusal shows that the app accepted the setting.
        var exception = Should.Throw<PostgresException>(app.StartServer);

        exception.SqlState.ShouldBe(PostgresErrorCodes.InvalidPassword);
    }

    private Dictionary<string, string> SettingsWithDevelopmentPassword(string publicUrl) =>
        new(postgres.SettingsFor("postgres"))
        {
            ["FLOWE_PUBLIC_BASE_URL"] = publicUrl,
            ["FLOWE_DB_PASSWORD"] = DatabaseOptions.DevelopmentPassword,
        };
}
