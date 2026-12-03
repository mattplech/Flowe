// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Projects;

/// <summary>The project limits from the server configuration (requirements §7.1, architecture: Limits).</summary>
/// <param name="MaxOwnedProjectsPerUser">How many projects one user may own; 0 means no limit.</param>
public sealed record ProjectLimits(int MaxOwnedProjectsPerUser)
{
    public bool AllowsAnotherProject(int ownedProjects) =>
        MaxOwnedProjectsPerUser == 0 || ownedProjects < MaxOwnedProjectsPerUser;
}
