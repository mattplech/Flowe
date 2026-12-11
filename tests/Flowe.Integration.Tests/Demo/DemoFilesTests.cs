// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Demo;
using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Demo;

/// <summary>Requirements §4.6: the README and the Compose files say what demo mode does.</summary>
public sealed class DemoFilesTests
{
    [Fact]
    public void The_README_lists_every_demo_account_with_the_password()
    {
        var readme = File.ReadAllText(Repository.PathOf("README.md"));

        readme.ShouldContain($"`{DemoAccounts.Password}`");
        foreach (var account in DemoAccounts.All)
        {
            readme.ShouldContain($"| `{account.Username}` |");
        }
    }

    [Fact]
    public void The_demo_stack_turns_demo_mode_on_at_a_local_address_and_keeps_nothing()
    {
        var demo = File.ReadAllText(Repository.PathOf("docker-compose.demo.yml"));

        demo.ShouldContain("name: flowe-demo");
        demo.ShouldContain("FLOWE_DEMO: \"true\"");
        demo.ShouldContain("FLOWE_PUBLIC_BASE_URL: http://localhost:8090");
        demo.ShouldNotContain("type: volume");
        demo.Split('\n').Count(line => line.Contains("volumes: !override", StringComparison.Ordinal)).ShouldBe(2);
    }

    [Fact]
    public void The_main_stack_never_passes_demo_mode_on()
    {
        var compose = File.ReadAllText(ComposeFile.Path);

        compose.ShouldNotContain("FLOWE_DEMO");
    }
}
