// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Columns;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects;

/// <summary>Projects for commands.</summary>
public interface IProjectRepository
{
    /// <summary>
    /// Adds a new project with its first columns, and claims its key for good. Its task counter and
    /// its last change time start with it (ADR 0042).
    /// </summary>
    void Add(Project project, IReadOnlyList<Column> columns);

    /// <summary>The keys among these that a project uses or used, which can therefore never be given out again.</summary>
    Task<IReadOnlySet<string>> FindTakenKeysAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken);

    /// <summary>How many projects the user owns, for the project limit (requirements §7.1).</summary>
    Task<int> CountOwnedAsync(Guid userId, CancellationToken cancellationToken);
}
