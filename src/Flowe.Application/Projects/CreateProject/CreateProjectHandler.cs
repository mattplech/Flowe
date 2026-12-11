// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Users;
using Flowe.Domain.Columns;
using Flowe.Domain.Common;
using Flowe.Domain.Projects;
using Flowe.Domain.Tags;

namespace Flowe.Application.Projects.CreateProject;

internal sealed class CreateProjectHandler(
    IActorContext actorContext,
    IUserRepository users,
    IProjectRepository projects,
    IProjectReader projectReader,
    ProjectKeys projectKeys,
    ProjectLimits limits,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<CreateProject, ProjectSummary>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.ProjectWork);

    public async Task<Result<ProjectSummary>> HandleAsync(CreateProject command, CancellationToken cancellationToken)
    {
        var userId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Creating a project needs a signed-in user.");

        // The user's row is locked first, so two projects created at once can't both pass the limit.
        await users.LockAsync(userId, cancellationToken);
        if (!limits.AllowsAnotherProject(await projects.CountOwnedAsync(userId, cancellationToken)))
        {
            return Errors.ProjectLimitReached with
            {
                Message = string.Create(
                    CultureInfo.InvariantCulture,
                    $"You already own {limits.MaxOwnedProjectsPerUser} projects, the most allowed. Delete one of them or transfer its ownership to create another."),
            };
        }

        IReadOnlyList<NewProjectTag> tags =
            [.. (command.Tags ?? []).Select(tag => new NewProjectTag(TagName.Create(tag.Name), tag.Color.ToDomain()))];
        if (Project.CheckNewTags(tags) is { } tagError)
        {
            return Errors.FromDomain(tagError);
        }

        ProjectKey key;
        if (command.Key is { } typed)
        {
            key = ProjectKey.Create(typed);
            if ((await projects.FindTakenKeysAsync([key.Value], cancellationToken)).Count > 0)
            {
                return Errors.ProjectKeyUnavailable;
            }
        }
        else
        {
            key = await projectKeys.FirstFreeAsync(command.Name, cancellationToken);
        }

        var now = timeProvider.GetUtcNow();
        var project = Project.Create(
            Guid.CreateVersion7(now),
            key,
            ProjectName.Create(command.Name),
            MarkdownText.Create(command.Description, Project.DescriptionMaxLength),
            command.Color.ToDomain(),
            userId,
            now,
            tags,
            () => Guid.CreateVersion7(now));
        projects.Add(project, Column.ForNewProject(project.Id, () => Guid.CreateVersion7(now), now));
        await unitOfWork.CommitAsync(cancellationToken);

        return await projectReader.FindSummaryAsync(project.Id, userId, cancellationToken)
            ?? throw new InvalidOperationException("A project that was just created can be read.");
    }
}
