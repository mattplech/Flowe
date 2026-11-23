// SPDX-License-Identifier: AGPL-3.0-or-later

using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Flowe.Architecture.Tests;

/// <summary>
/// The dependency rules of the architecture's Solution structure section that project references
/// can't express. Namespaces follow folders and projects (IDE0130), so a namespace stands for its
/// project. Layers without code yet pass without checking anything, rather than failing.
/// </summary>
public sealed class LayerTests
{
    public static TheoryData<string, string> ForbiddenDependencies { get; } = new()
    {
        // Application: use cases only, behind ports.
        { "Flowe.Application", "Flowe.Infrastructure" },
        { "Flowe.Application", "Flowe.Api" },
        { "Flowe.Application", "Flowe.Mcp" },
        { "Flowe.Application", "Flowe.Web" },
        { "Flowe.Application", "Microsoft.EntityFrameworkCore" },
        { "Flowe.Application", "Npgsql" },
        { "Flowe.Application", "Microsoft.AspNetCore" },
        { "Flowe.Application", "Microsoft.Extensions.Identity" },
        { "Flowe.Application", "ModelContextProtocol" },

        // Infrastructure implements ports and never reaches up into presentation.
        { "Flowe.Infrastructure", "Flowe.Api" },
        { "Flowe.Infrastructure", "Flowe.Mcp" },
        { "Flowe.Infrastructure", "Flowe.Web" },

        // Presentation sees only Application (ADR 0001).
        { "Flowe.Api", "Flowe.Domain" },
        { "Flowe.Api", "Flowe.Infrastructure" },
        { "Flowe.Api", "Microsoft.EntityFrameworkCore" },
        { "Flowe.Api", "Npgsql" },
        { "Flowe.Api", "OpenIddict.EntityFrameworkCore" },
        { "Flowe.Api", "ModelContextProtocol" },
        { "Flowe.Mcp", "Flowe.Domain" },
        { "Flowe.Mcp", "Flowe.Infrastructure" },
        { "Flowe.Mcp", "Microsoft.EntityFrameworkCore" },
        { "Flowe.Mcp", "Npgsql" },

        // The host's CLI subcommands are presentation code too (architecture: Layer responsibilities).
        { "Flowe.Web.Cli", "Flowe.Domain" },
        { "Flowe.Web.Cli", "Flowe.Infrastructure" },
        { "Flowe.Web.Cli", "Microsoft.EntityFrameworkCore" },
        { "Flowe.Web.Cli", "Npgsql" },
    };

    [Fact]
    public void Domain_depends_only_on_the_base_class_library() =>
        Types().That().ResideInNamespaceOrBelow("Flowe.Domain")
            .Should().OnlyDependOn(Types().That().ResideInNamespaceOrBelow("Flowe.Domain")
                .Or().ResideInNamespaceOrBelow("System"))
            .WithoutRequiringPositiveResults()
            .Check(FloweArchitecture.Model);

    [Theory]
    [MemberData(nameof(ForbiddenDependencies))]
    public void Code_does_not_use_what_its_layer_forbids(string layer, string forbidden) =>
        Types().That().ResideInNamespaceOrBelow(layer)
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceOrBelow(forbidden)
            .WithoutRequiringPositiveResults()
            .Check(FloweArchitecture.Model);
}
