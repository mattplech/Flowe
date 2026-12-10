// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Projects;

/// <summary>The read side of projects: projections straight into DTOs, without change tracking (architecture: Persistence).</summary>
public interface IProjectReader
{
    /// <summary>Every project the user is a member of, most recently changed first.</summary>
    Task<IReadOnlyList<ProjectSummary>> ListForMemberAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>The project as the user sees it on the home page, with their permissions; none when they aren't a member.</summary>
    Task<ProjectSummary?> FindSummaryAsync(Guid projectId, Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// The project for Project details and its settings, without the user's permissions, which the
    /// caller adds. Inside a command, it is read in the command's transaction, after its change.
    /// </summary>
    Task<ProjectDetails> GetDetailsAsync(Guid projectId, CancellationToken cancellationToken);
}
