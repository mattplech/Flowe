// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Tasks;
using Flowe.Domain.Projects;
using Flowe.Domain.Tasks;

namespace Flowe.Application.Members;

/// <summary>What the membership use cases share.</summary>
internal static class Membership
{
    public static Guid UserIdOf(IActorContext actorContext) =>
        actorContext.Actor?.UserId ?? throw new InvalidOperationException("Membership changes are made by a signed-in user.");

    /// <summary>
    /// The actor's role in the locked project, whose rank bounds what they may do (requirements §7.3);
    /// none when they stopped being a member between the authorization and the lock.
    /// </summary>
    public static ProjectRole? ActingRole(Project project, Guid actorId) =>
        project.FindMember(actorId) is { } member ? ProjectRole.ById(member.RoleId) : null;

    /// <summary>
    /// Removes the user's task assignments in the project in one statement and records one bulk
    /// event for them, when there were any (requirements §7.4, architecture: Hot paths and bulk changes).
    /// </summary>
    public static async Task UnassignEverywhereAsync(
        ITaskRepository tasks,
        IUnitOfWork unitOfWork,
        Project project,
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var unassigned = await tasks.UnassignEverywhereAsync(project.Id, userId, now, cancellationToken);
        if (unassigned.Count > 0)
        {
            unitOfWork.Record(new MemberUnassigned(
                project.Id,
                userId,
                [.. unassigned.Select(task => new UnassignedTask(task.TaskId, TaskKey.Of(project.Key, task.Number).Value, task.Title))]));
        }
    }
}
