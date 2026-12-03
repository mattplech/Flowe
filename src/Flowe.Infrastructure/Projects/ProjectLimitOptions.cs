// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace Flowe.Infrastructure.Projects;

/// <summary>The project limits of the server configuration (requirements §7.1, architecture: Configuration).</summary>
public sealed class ProjectLimitOptions
{
    /// <summary>How many projects one user may own; 0 means no limit.</summary>
    [ConfigurationKeyName("FLOWE_MAX_OWNED_PROJECTS_PER_USER")]
    [Range(0, 1_000_000)]
    public int MaxOwnedProjectsPerUser { get; init; } = 100;
}
