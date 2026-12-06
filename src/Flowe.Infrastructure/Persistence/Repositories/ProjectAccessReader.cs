// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Domain.Projects;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

/// <summary>
/// Resolves a project request's project, named directly or through one of its tasks, and the actor's
/// membership (architecture: Authorization, Resolving project access). A project the user isn't a
/// member of is reported like one that doesn't exist, and so is the project of a task that doesn't. Access through <c>AccessProjectContent</c> arrives with the admin area.
/// </summary>
internal sealed class ProjectAccessReader(FloweDbContext db, UnitOfWork unitOfWork) : IProjectAccessReader
{
    public async Task<ProjectAccess?> FindAsync(ProjectLocator project, Guid userId, CancellationToken cancellationToken)
    {
        // Inside a command, the lookup runs in the command's transaction.
        await unitOfWork.EnsureTransactionAsync(cancellationToken);

        var projects = db.Projects.AsNoTracking();
        if (project.Id is { } id)
        {
            projects = projects.Where(row => row.Id == id);
        }
        else if (project.TaskId is { } taskId)
        {
            projects = projects.Where(row => db.Tasks.Any(task => task.Id == taskId && task.ProjectId == row.Id));
        }
        else if (ProjectKey.Check(project.Key) is null)
        {
            var key = ProjectKey.Create(project.Key!);
            projects = projects.Where(row => row.Key == key);
        }
        else
        {
            return null;
        }

        var membership = await (
            from row in projects
            from member in row.Members.Where(member => member.UserId == userId)
            join role in db.ProjectRoles.AsNoTracking() on member.RoleId equals role.Id
            select new { row.Id, row.Key, role.Permissions }).SingleOrDefaultAsync(cancellationToken);
        return membership is null
            ? null
            : new ProjectAccess(membership.Id, membership.Key.Value, membership.Permissions.ToHashSet());
    }
}
