// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Reflection;
using ArchUnitNET.Loader;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;

namespace Flowe.Architecture.Tests;

/// <summary>The production assemblies, loaded once for every rule.</summary>
internal static class FloweArchitecture
{
    public static ArchitectureModel Model { get; } = new ArchLoader()
        .LoadAssemblies(
            Assembly.Load("Flowe.Domain"),
            Assembly.Load("Flowe.Application"),
            Assembly.Load("Flowe.Infrastructure"),
            Assembly.Load("Flowe.Api"),
            Assembly.Load("Flowe.Mcp"),
            Assembly.Load("flowe"))
        .Build();
}
