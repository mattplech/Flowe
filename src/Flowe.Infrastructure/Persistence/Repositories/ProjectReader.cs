// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Application.Projects;
using Flowe.Domain.Common;
using Flowe.Domain.Projects;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class ProjectReader(FloweDbContext db, UnitOfWork unitOfWork) : IProjectReader
{
    public async Task<IReadOnlyList<ProjectSummary>> ListForMemberAsync(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await Summaries(db.Projects, userId).ToListAsync(cancellationToken);
        var tags = await TagsOfAsync(db, [.. rows.Select(row => row.Id)], cancellationToken);
        return [.. rows.Select(row => ToSummary(row, tags[row.Id])).OrderByDescending(summary => summary.LastChangedAt).ThenBy(summary => summary.Key, StringComparer.Ordinal)];
    }

    public async Task<ProjectSummary?> FindSummaryAsync(Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        var row = await Summaries(db.Projects.Where(project => project.Id == projectId), userId).SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : ToSummary(row, (await TagsOfAsync(db, [row.Id], cancellationToken))[row.Id]);
    }

    public async Task<ProjectDetails> GetDetailsAsync(Guid projectId, CancellationToken cancellationToken)
    {
        // Inside a command, the project is read in the command's transaction, after its change.
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        var row = await (
            from project in db.Projects.AsNoTracking().Where(project => project.Id == projectId)
            from owner in project.Members.Where(member => member.RoleId == ProjectRole.Owner.Id)
            join ownerUser in db.Users.AsNoTracking() on owner.UserId equals ownerUser.Id
            join creator in db.Users.AsNoTracking() on project.CreatedBy equals creator.Id
            join lastChange in db.ProjectLastChanges.AsNoTracking() on project.Id equals lastChange.ProjectId
            select new
            {
                project.Id,
                project.Key,
                project.Name,
                project.Description,
                project.Color,
                OwnerId = ownerUser.Id,
                OwnerUsername = ownerUser.Username,
                OwnerDisplayName = ownerUser.DisplayName,
                MemberCount = project.Members.Count,
                TaskCount = db.Tasks.Count(task => task.ProjectId == project.Id),
                project.CreatedAt,
                CreatorId = creator.Id,
                CreatorUsername = creator.Username,
                CreatorDisplayName = creator.DisplayName,
                lastChange.ChangedAt,
                project.Version,
            }).SingleAsync(cancellationToken);

        return new ProjectDetails(
            row.Id,
            row.Key.Value,
            row.Name.Value,
            row.Description.Value,
            row.Color.ToContract(),
            [.. (await TagsOfAsync(db, [projectId], cancellationToken))[projectId]],
            new UserSummary(row.OwnerId, row.OwnerUsername.Value, row.OwnerDisplayName.Value),
            row.MemberCount,
            row.TaskCount,
            row.CreatedAt,
            new UserSummary(row.CreatorId, row.CreatorUsername.Value, row.CreatorDisplayName.Value),
            row.ChangedAt,
            row.Version,
            Permissions: []);
    }

    /// <summary>The projects among these that the user is a member of, with their permissions in each.</summary>
    private IQueryable<SummaryRow> Summaries(IQueryable<Project> projects, Guid userId) =>
        from project in projects.AsNoTracking()
        from membership in project.Members.Where(member => member.UserId == userId)
        join role in db.ProjectRoles.AsNoTracking() on membership.RoleId equals role.Id
        from owner in project.Members.Where(member => member.RoleId == ProjectRole.Owner.Id)
        join user in db.Users.AsNoTracking() on owner.UserId equals user.Id
        join lastChange in db.ProjectLastChanges.AsNoTracking() on project.Id equals lastChange.ProjectId
        select new SummaryRow(
            project.Id,
            project.Key,
            project.Name,
            project.Color,
            user.Id,
            user.Username,
            user.DisplayName,
            db.Tasks.Count(task => task.ProjectId == project.Id),
            lastChange.ChangedAt,
            role.Permissions,
            db.ProjectUserStates.Any(state => state.ProjectId == project.Id && state.UserId == userId && state.Favorite),
            db.ProjectUserStates
                .Where(state => state.ProjectId == project.Id && state.UserId == userId)
                .Select(state => state.LastOpenedAt)
                .FirstOrDefault());

    /// <summary>The project tags of these projects, in the order they were created.</summary>
    public static async Task<ILookup<Guid, ProjectTagSummary>> TagsOfAsync(FloweDbContext db, IReadOnlyCollection<Guid> projectIds, CancellationToken cancellationToken)
    {
        var tags = await db.Projects.AsNoTracking()
            .Where(project => projectIds.Contains(project.Id))
            .SelectMany(project => project.Tags, (project, tag) => new { ProjectId = project.Id, tag.Id, tag.Name, tag.Color, tag.Position, tag.Version })
            .ToListAsync(cancellationToken);
        return tags
            .OrderBy(tag => tag.Position)
            .ToLookup(tag => tag.ProjectId, tag => new ProjectTagSummary(tag.Id, tag.Name.Value, tag.Color.ToContract(), tag.Version));
    }

    // The value objects are stored through converters, so their text is read after the query.
    private static ProjectSummary ToSummary(SummaryRow row, IEnumerable<ProjectTagSummary> tags) => new(
        row.Id,
        row.Key.Value,
        row.Name.Value,
        row.Color.ToContract(),
        [.. tags],
        new UserSummary(row.OwnerId, row.OwnerUsername.Value, row.OwnerDisplayName.Value),
        row.TaskCount,
        row.LastChangedAt,
        [.. row.Permissions.Order().Select(permission => permission.ToContract())],
        row.Favorite,
        row.LastOpenedAt);

    private sealed record SummaryRow(
        Guid Id,
        ProjectKey Key,
        ProjectName Name,
        PaletteColor Color,
        Guid OwnerId,
        Username OwnerUsername,
        DisplayName OwnerDisplayName,
        int TaskCount,
        DateTimeOffset LastChangedAt,
        ProjectPermission[] Permissions,
        bool Favorite,
        DateTimeOffset? LastOpenedAt);
}
