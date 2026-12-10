// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Events;
using Flowe.Application.Logs;
using Flowe.Application.Users;
using Flowe.Domain.Common;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects;

/// <summary>
/// Records the changes of projects themselves in their activity log (requirements §10.1). A
/// project's deletion removes its log, so the audit log records it instead (<see cref="ProjectAuditing"/>).
/// </summary>
internal sealed class ProjectActivity(ActivityRecorder recorder, IUserRepository users)
    : IInTransactionEventHandler<ProjectCreated>,
        IInTransactionEventHandler<ProjectUpdated>,
        IInTransactionEventHandler<OwnershipTransferred>
{
    public Task HandleAsync(ProjectCreated domainEvent, CancellationToken cancellationToken)
    {
        recorder.Record(
            domainEvent.ProjectId,
            ActivityActions.ProjectCreated,
            new ActivityTarget(ActivityTargetTypes.Project, domainEvent.ProjectId, domainEvent.Name));
        return Task.CompletedTask;
    }

    /// <summary>The description is recorded as changed, without its text (requirements §10.1).</summary>
    public Task HandleAsync(ProjectUpdated domainEvent, CancellationToken cancellationToken)
    {
        List<FieldChange> changes = [];
        if (domainEvent.NewName is { } newName)
        {
            changes.Add(new FieldChange("name", domainEvent.OldName, newName));
        }

        if (domainEvent.DescriptionChanged)
        {
            changes.Add(new FieldChange("description", null, null));
        }

        if (domainEvent is { OldColor: { } oldColor, NewColor: { } newColor })
        {
            changes.Add(new FieldChange("color", ColorName(oldColor), ColorName(newColor)));
        }

        recorder.Record(
            domainEvent.ProjectId,
            ActivityActions.ProjectUpdated,
            new ActivityTarget(ActivityTargetTypes.Project, domainEvent.ProjectId, domainEvent.Name),
            changes: changes);
        return Task.CompletedTask;
    }

    /// <summary>The owner change names both people by username, which can't be mistaken for anyone else's.</summary>
    public async Task HandleAsync(OwnershipTransferred domainEvent, CancellationToken cancellationToken)
    {
        recorder.Record(
            domainEvent.ProjectId,
            ActivityActions.OwnershipTransferred,
            new ActivityTarget(ActivityTargetTypes.Project, domainEvent.ProjectId, domainEvent.ProjectName),
            changes:
            [
                new FieldChange(
                    "owner",
                    await UsernameAsync(domainEvent.PreviousOwnerId, cancellationToken),
                    await UsernameAsync(domainEvent.NewOwnerId, cancellationToken)),
            ]);
    }

    /// <summary>The color as the API names it, so the log reads like the API.</summary>
    private static string ColorName(PaletteColor color) => JsonNamingPolicy.CamelCase.ConvertName(color.ToContract().ToString());

    private async Task<string> UsernameAsync(Guid userId, CancellationToken cancellationToken) =>
        (await users.FindAsync(userId, cancellationToken) ?? throw new InvalidOperationException("Members exist.")).Username.Value;
}
