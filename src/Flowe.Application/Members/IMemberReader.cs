// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Members;

/// <summary>The read side of members and invitations: projections straight into DTOs, without change tracking.</summary>
public interface IMemberReader
{
    /// <summary>The project's members, highest role first, then by display name.</summary>
    Task<IReadOnlyList<MemberSummary>> ListMembersAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>The project's pending invitations, highest offered role first, then oldest first.</summary>
    Task<IReadOnlyList<PendingInvitation>> ListInvitationsAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>One pending invitation of the project, read after a change inside the same request.</summary>
    Task<PendingInvitation?> FindInvitationAsync(Guid projectId, Guid invitationId, CancellationToken cancellationToken);

    /// <summary>One member of the project, read after a change inside the same request.</summary>
    Task<MemberSummary?> FindMemberAsync(Guid projectId, Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Active users whose username or display name contains the text, regardless of letter case,
    /// marked as members or invited ones of the project, ordered by display name.
    /// </summary>
    Task<IReadOnlyList<Invitee>> SearchInviteesAsync(Guid projectId, string text, int limit, CancellationToken cancellationToken);

    /// <summary>The user's pending invitations, newest first.</summary>
    Task<IReadOnlyList<OwnInvitation>> ListOwnInvitationsAsync(Guid userId, CancellationToken cancellationToken);
}
