// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Projects;

namespace Flowe.Application.Projects;

/// <summary>
/// The first free key a project's name yields (requirements §7.1). A generated key is always free
/// when it is shown, and creating a project with a generated key takes the next free one at that
/// moment.
/// </summary>
public sealed class ProjectKeys(IProjectRepository projects)
{
    /// <summary>Candidates are looked up in batches, so a common name costs one query, not dozens.</summary>
    private const int BatchSize = 25;

    public async Task<ProjectKey> FirstFreeAsync(string? name, CancellationToken cancellationToken)
    {
        foreach (var batch in ProjectKeyGenerator.Candidates(name).Chunk(BatchSize))
        {
            var taken = await projects.FindTakenKeysAsync(batch, cancellationToken);
            if (batch.FirstOrDefault(candidate => !taken.Contains(candidate)) is { } free)
            {
                return ProjectKey.Create(free);
            }
        }

        throw new InvalidOperationException("The candidates of a project key never run out.");
    }
}
