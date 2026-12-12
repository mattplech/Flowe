// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Projects;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Flowe.Infrastructure.Persistence.Repositories;

/// <summary>
/// Each change is one upsert, so two tabs starring or opening the same project at once can't
/// collide. The upsert writes only for a member; the foreign key to the membership catches a
/// member who leaves at that very moment.
/// </summary>
internal sealed class ProjectUserStates(FloweDbContext db, UnitOfWork unitOfWork) : IProjectUserStates
{
    public async Task<bool> SetFavoriteAsync(Guid projectId, Guid userId, bool favorite, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await PersonalRowWrites.ChangedAnyRowAsync(() => db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO project_user_states (project_id, user_id, favorite)
            SELECT {projectId}, {userId}, {favorite}
            WHERE EXISTS (SELECT FROM project_members WHERE project_id = {projectId} AND user_id = {userId})
            ON CONFLICT (project_id, user_id) DO UPDATE SET favorite = excluded.favorite
            """,
            cancellationToken));
    }

    public async Task<bool> RecordOpenedAsync(Guid projectId, Guid userId, DateTimeOffset openedAt, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await PersonalRowWrites.ChangedAnyRowAsync(() => db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO project_user_states (project_id, user_id, favorite, last_opened_at)
            SELECT {projectId}, {userId}, FALSE, {openedAt}
            WHERE EXISTS (SELECT FROM project_members WHERE project_id = {projectId} AND user_id = {userId})
            ON CONFLICT (project_id, user_id)
            DO UPDATE SET last_opened_at = GREATEST(project_user_states.last_opened_at, excluded.last_opened_at)
            """,
            cancellationToken));
    }
}

/// <summary>Writes of personal rows that belong to something which may go away at that very moment.</summary>
internal static class PersonalRowWrites
{
    /// <summary>
    /// Whether the write changed a row. A foreign key that refuses it means the row's owner (a
    /// membership, a column) was deleted by a request that committed meanwhile, which counts as
    /// not found. The transaction is then unusable, so the caller returns without committing.
    /// </summary>
    public static async Task<bool> ChangedAnyRowAsync(Func<Task<int>> write)
    {
        try
        {
            return await write() > 0;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return false;
        }
    }
}
