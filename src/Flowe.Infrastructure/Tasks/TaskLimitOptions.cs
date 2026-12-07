// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace Flowe.Infrastructure.Tasks;

/// <summary>The task limit of the server configuration (requirements §14.5, architecture: Configuration).</summary>
public sealed class TaskLimitOptions
{
    /// <summary>How many tasks a project may hold, trash included, archived tasks not.</summary>
    [ConfigurationKeyName("FLOWE_MAX_TASKS_PER_PROJECT")]
    [Range(1, 1_000_000)]
    public int MaxTasksPerProject { get; init; } = 10_000;
}
