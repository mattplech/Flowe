// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Events;
using Flowe.Application.Logs;
using Flowe.Application.Users;
using Flowe.Domain.Projects;

namespace Flowe.Application.Members;

/// <summary>
/// Records membership changes in the project's activity log (requirements §7.4, §10.1), labelled
/// with the person's username, which can't be mistaken for anyone else's.
/// </summary>
internal sealed class MemberActivity(ActivityRecorder recorder, IUserRepository users)
    : IInTransactionEventHandler<MemberInvited>,
        IInTransactionEventHandler<InvitationRoleChanged>,
        IInTransactionEventHandler<InvitationRevoked>,
        IInTransactionEventHandler<InvitationAccepted>,
        IInTransactionEventHandler<InvitationDeclined>,
        IInTransactionEventHandler<MemberRoleChanged>,
        IInTransactionEventHandler<MemberRemoved>,
        IInTransactionEventHandler<MemberLeft>
{
    public Task HandleAsync(MemberInvited domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(domainEvent.ProjectId, ActivityActions.MemberInvited, domainEvent.UserId, cancellationToken, RoleChange(null, domainEvent.RoleId));

    public Task HandleAsync(InvitationRoleChanged domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(
            domainEvent.ProjectId,
            ActivityActions.InvitationRoleChanged,
            domainEvent.UserId,
            cancellationToken,
            RoleChange(domainEvent.OldRoleId, domainEvent.NewRoleId));

    public Task HandleAsync(InvitationRevoked domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(domainEvent.ProjectId, ActivityActions.InvitationRevoked, domainEvent.UserId, cancellationToken);

    public Task HandleAsync(InvitationAccepted domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(domainEvent.ProjectId, ActivityActions.InvitationAccepted, domainEvent.UserId, cancellationToken, RoleChange(null, domainEvent.RoleId));

    public Task HandleAsync(InvitationDeclined domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(domainEvent.ProjectId, ActivityActions.InvitationDeclined, domainEvent.UserId, cancellationToken);

    public Task HandleAsync(MemberRoleChanged domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(
            domainEvent.ProjectId,
            ActivityActions.MemberRoleChanged,
            domainEvent.UserId,
            cancellationToken,
            RoleChange(domainEvent.OldRoleId, domainEvent.NewRoleId));

    public Task HandleAsync(MemberRemoved domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(domainEvent.ProjectId, ActivityActions.MemberRemoved, domainEvent.UserId, cancellationToken, RoleChange(domainEvent.RoleId, null));

    public Task HandleAsync(MemberLeft domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(domainEvent.ProjectId, ActivityActions.MemberLeft, domainEvent.UserId, cancellationToken);

    /// <summary>The role as the API names it, so the log reads like the API.</summary>
    private static string? RoleText(Guid? roleId) =>
        roleId is { } id ? JsonNamingPolicy.CamelCase.ConvertName(RoleMapping.RoleNameOf(id).ToString()) : null;

    private static FieldChange RoleChange(Guid? oldRoleId, Guid? newRoleId) => new("role", RoleText(oldRoleId), RoleText(newRoleId));

    private async Task RecordAsync(Guid projectId, string action, Guid userId, CancellationToken cancellationToken, FieldChange? change = null)
    {
        var user = await users.FindAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("Members and invited users exist.");
        recorder.Record(
            projectId,
            action,
            new ActivityTarget(ActivityTargetTypes.Member, userId, user.Username.Value),
            changes: change is null ? null : [change]);
    }
}
