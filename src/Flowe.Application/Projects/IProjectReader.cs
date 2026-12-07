// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Projects;

/// <summary>The read side of projects: projections straight into DTOs, without change tracking (architecture: Persistence).</summary>
public interface IProjectReader
{
    /// <summary>Every project the user is a member of, most recently changed first.</summary>
    Task<IReadOnlyList<ProjectSummary>> ListForMemberAsync(Guid userId, CancellationToken cancellationToken);

    Task<ProjectSummary?> FindSummaryAsync(Guid projectId, CancellationToken cancellationToken);
}
