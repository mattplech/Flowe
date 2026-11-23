// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Integration.Tests.TestHost;

public sealed class PostgresServerTests
{
    [Fact]
    public void Tests_run_on_the_database_image_that_Compose_runs()
    {
        var compose = File.ReadAllText(Repository.PathOf("docker-compose.yml"));

        compose.ShouldContain($"image: {PostgresServer.Image}");
    }
}
