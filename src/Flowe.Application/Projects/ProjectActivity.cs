// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Events;
using Flowe.Application.Logs;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects;

/// <summary>Records the changes of projects themselves in their activity log (requirements §10.1).</summary>
internal sealed class ProjectActivity(ActivityRecorder recorder) : IInTransactionEventHandler<ProjectCreated>
{
    public Task HandleAsync(ProjectCreated domainEvent, CancellationToken cancellationToken)
    {
        recorder.Record(
            domainEvent.ProjectId,
            ActivityActions.ProjectCreated,
            new ActivityTarget(ActivityTargetTypes.Project, domainEvent.ProjectId, domainEvent.Name));
        return Task.CompletedTask;
    }
}
