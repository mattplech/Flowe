// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;

namespace Flowe.Application.Projects;

/// <summary>What the project operations answer with.</summary>
internal static class ProjectResults
{
    /// <summary>The project's details with the actor's permissions in it.</summary>
    public static async Task<ProjectDetails> ReadAsync(IProjectReader projects, ProjectAccess access, CancellationToken cancellationToken) =>
        await projects.GetDetailsAsync(access.ProjectId, cancellationToken) with
        {
            Permissions = [.. access.Permissions.Order().Select(permission => permission.ToContract())],
        };
}
