// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Projects;

namespace Flowe.Application.Common.Authorization;

/// <summary>
/// What the actor may do in the project a request names: the permissions of their membership's role
/// (architecture: Authorization, Resolving project access). The authorization step resolves it, and
/// the handler works within <see cref="ProjectId"/> only.
/// </summary>
public sealed record ProjectAccess(Guid ProjectId, string ProjectKey, IReadOnlySet<ProjectPermission> Permissions)
{
    public bool Has(ProjectPermission permission) => Permissions.Contains(permission);
}

/// <summary>Finds a project and the actor's access to it.</summary>
public interface IProjectAccessReader
{
    /// <summary>The user's access to the project, or none when it doesn't exist or the user isn't a member.</summary>
    Task<ProjectAccess?> FindAsync(Requests.ProjectLocator project, Guid userId, CancellationToken cancellationToken);
}
