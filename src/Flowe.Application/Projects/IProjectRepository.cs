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

    /// <summary>
    /// Locks the project's row and loads the project with its members and pending invitations, for
    /// a change of its fields, its membership or its ownership, or its deletion (architecture: Concurrency).
    /// </summary>
    Task<Project> GetForChangeAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the locked project with everything in it, in one statement whose cascades remove its
    /// columns, tasks, members, invitations and activity log; its key stays claimed, retired at
    /// <paramref name="now"/> (requirements §7.1). The project's events are still committed.
    /// </summary>
    Task DeleteAsync(Project project, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>
    /// Finds the project a user's own pending invitation belongs to, then locks and loads it like
    /// <see cref="GetForChangeAsync"/>; none when the user has no such invitation.
    /// </summary>
    Task<Project?> GetForInvitationAnswerAsync(Guid invitationId, Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Locks the project's row for share, so its memberships can't change until the transaction
    /// ends while other assignments run in parallel, and returns the roles of the given users who
    /// are members (architecture: Concurrency). Given no users, it locks nothing.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, Guid>> LockMemberRolesAsync(Guid projectId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken);
}
