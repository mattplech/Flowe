// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Events;
using Flowe.Application.Logs;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects;

/// <summary>
/// A project's deletion removes its activity log, so the audit log records it, with the project's
/// key and name (requirements §7.1, §10.2).
/// </summary>
internal sealed class ProjectAuditing(AuditRecorder auditRecorder) : IInTransactionEventHandler<ProjectDeleted>
{
    public Task HandleAsync(ProjectDeleted domainEvent, CancellationToken cancellationToken) =>
        auditRecorder.RecordAsync(
            AuditActions.ProjectDeleted,
            targetUserId: null,
            cancellationToken,
            targetProject: new AuditedProject(domainEvent.ProjectId, domainEvent.Key, domainEvent.Name, domainEvent.OwnerId));
}
