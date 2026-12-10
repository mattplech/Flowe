// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Projects;
using Flowe.Domain.Columns;
using Flowe.Domain.Projects;
using Flowe.Infrastructure.Persistence.Locking;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class ProjectRepository(FloweDbContext db, UnitOfWork unitOfWork) : IProjectRepository
{
    public void Add(Project project, IReadOnlyList<Column> columns)
    {
        db.Projects.Add(project);
        db.Columns.AddRange(columns);
        db.ProjectKeys.Add(new ProjectKeyClaim { Key = project.Key.Value, ProjectId = project.Id });
        db.ProjectTaskCounters.Add(new ProjectTaskCounter { ProjectId = project.Id });
        db.ProjectLastChanges.Add(new ProjectLastChange { ProjectId = project.Id, ChangedAt = project.CreatedAt });
    }

    public async Task<IReadOnlySet<string>> FindTakenKeysAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        var taken = await db.ProjectKeys
            .Where(claim => keys.Contains(claim.Key))
            .Select(claim => claim.Key)
            .ToListAsync(cancellationToken);
        return taken.ToHashSet(StringComparer.Ordinal);
    }

    public async Task<int> CountOwnedAsync(Guid userId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await db.Projects.CountAsync(
            project => project.Members.Any(member => member.UserId == userId && member.RoleId == ProjectRole.Owner.Id),
            cancellationToken);
    }

    public async Task<Project> GetForChangeAsync(Guid projectId, CancellationToken cancellationToken) =>
        await LoadLockedAsync(projectId, cancellationToken)
            ?? throw new InvalidOperationException("The authorized project exists until it is deleted, which locks it too.");

    public async Task DeleteAsync(Project project, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // The key's row loses its project through the foreign key and keeps the key retired for good.
        await db.ProjectKeys
            .Where(claim => claim.ProjectId == project.Id)
            .ExecuteUpdateAsync(claim => claim.SetProperty(row => row.RetiredAt, now), cancellationToken);
        await db.Projects.Where(row => row.Id == project.Id).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<Project?> GetForInvitationAnswerAsync(Guid invitationId, Guid userId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        var projectId = await db.Projects
            .Where(project => project.Invitations.Any(invitation => invitation.Id == invitationId && invitation.UserId == userId))
            .Select(project => (Guid?)project.Id)
            .SingleOrDefaultAsync(cancellationToken);

        // The invitation may have been answered or revoked between the lookup and the lock; the
        // aggregate then reports it as not found.
        return projectId is { } id ? await LoadLockedAsync(id, cancellationToken) : null;
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> LockMemberRolesAsync(
        Guid projectId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return new Dictionary<Guid, Guid>();
        }

        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        await db.Projects.Where(project => project.Id == projectId)
            .ForShare(LockLevel.Project)
            .Select(project => project.Id)
            .ToListAsync(cancellationToken);
        var members = await db.Projects.AsNoTracking()
            .Where(project => project.Id == projectId)
            .SelectMany(project => project.Members)
            .Where(member => userIds.Contains(member.UserId))
            .Select(member => new { member.UserId, member.RoleId })
            .ToListAsync(cancellationToken);
        return members.ToDictionary(member => member.UserId, member => member.RoleId);
    }

    /// <summary>
    /// Locks the project's row alone, then loads the project with its members and invitations: a
    /// locking query must not join other tables (architecture: Concurrency).
    /// </summary>
    private async Task<Project?> LoadLockedAsync(Guid projectId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        var locked = await db.Projects.Where(project => project.Id == projectId)
            .ForNoKeyUpdate(LockLevel.Project)
            .Select(project => project.Id)
            .ToListAsync(cancellationToken);
        return locked.Count == 1
            ? await db.Projects.SingleAsync(project => project.Id == projectId, cancellationToken)
            : null;
    }
}
