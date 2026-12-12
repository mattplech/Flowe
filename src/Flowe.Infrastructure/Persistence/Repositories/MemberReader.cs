// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Members;
using Flowe.Domain.Projects;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class MemberReader(FloweDbContext db, UnitOfWork unitOfWork) : IMemberReader
{
    public Task<IReadOnlyList<MemberSummary>> ListMembersAsync(Guid projectId, CancellationToken cancellationToken) =>
        ListMembersAsync(db, projectId, cancellationToken);

    public async Task<MemberSummary?> FindMemberAsync(Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        // Inside a command, the member is read in the command's transaction, after its change.
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return (await ReadMembersAsync(db, projectId, userId, cancellationToken)).SingleOrDefault();
    }

    public async Task<IReadOnlyList<PendingInvitation>> ListInvitationsAsync(Guid projectId, CancellationToken cancellationToken) =>
        [.. (await ReadInvitationsAsync(projectId, null, cancellationToken))
            .OrderByDescending(invitation => ProjectRole.ById(invitation.RoleId).Rank)
            .ThenBy(invitation => invitation.InvitedAt)
            .Select(ToPendingInvitation)];

    public async Task<PendingInvitation?> FindInvitationAsync(Guid projectId, Guid invitationId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return (await ReadInvitationsAsync(projectId, invitationId, cancellationToken)).Select(ToPendingInvitation).SingleOrDefault();
    }

    public async Task<IReadOnlyList<Invitee>> SearchInviteesAsync(Guid projectId, string text, int limit, CancellationToken cancellationToken)
    {
        // The text is a parameter; only its LIKE wildcards are escaped, so it matches literally.
        var pattern = $"%{text.Replace(@"\", @"\\", StringComparison.Ordinal).Replace("%", @"\%", StringComparison.Ordinal).Replace("_", @"\_", StringComparison.Ordinal)}%";
        var active = JsonNamingPolicy.SnakeCaseLower.ConvertName(nameof(UserStatus.Active));
        var ids = await db.Database
            .SqlQuery<Guid>($"""
                SELECT id AS "Value" FROM users
                WHERE status = {active} AND (username ILIKE {pattern} OR display_name ILIKE {pattern})
                ORDER BY lower(display_name), username
                LIMIT {limit}
                """)
            .ToListAsync(cancellationToken);
        if (ids.Count == 0)
        {
            return [];
        }

        var users = await db.Users.AsNoTracking().Where(user => ids.Contains(user.Id)).ToListAsync(cancellationToken);
        var project = db.Projects.AsNoTracking().Where(row => row.Id == projectId);
        var members = await project.SelectMany(row => row.Members).Where(member => ids.Contains(member.UserId))
            .Select(member => member.UserId).ToListAsync(cancellationToken);
        var invited = await project.SelectMany(row => row.Invitations).Where(invitation => ids.Contains(invitation.UserId))
            .Select(invitation => invitation.UserId).ToListAsync(cancellationToken);

        return
        [
            .. ids.Select(id => users.Single(user => user.Id == id)).Select(user => new Invitee(
                PersonOf(user.Id, user.Username, user.DisplayName, user.AvatarFileId, user.AvatarThumbnailFileId),
                members.Contains(user.Id) ? InviteeStatus.Member
                    : invited.Contains(user.Id) ? InviteeStatus.Invited
                    : InviteeStatus.Available)),
        ];
    }

    public async Task<IReadOnlyList<OwnInvitation>> ListOwnInvitationsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await (
            from project in db.Projects.AsNoTracking()
            from invitation in project.Invitations
            where invitation.UserId == userId
            join inviter in db.Users.AsNoTracking() on invitation.InvitedBy equals inviter.Id
            select new
            {
                invitation.Id,
                ProjectId = project.Id,
                project.Key,
                project.Name,
                project.Color,
                invitation.RoleId,
                InviterId = inviter.Id,
                InviterUsername = inviter.Username,
                InviterDisplayName = inviter.DisplayName,
                invitation.InvitedAt,
            }).ToListAsync(cancellationToken);
        var tags = await ProjectReader.TagsOfAsync(db, [.. rows.Select(row => row.ProjectId).Distinct()], cancellationToken);
        return
        [
            .. rows.OrderByDescending(row => row.InvitedAt).Select(row => new OwnInvitation(
                row.Id,
                new InvitedProject(row.ProjectId, row.Key.Value, row.Name.Value, row.Color.ToContract(), [.. tags[row.ProjectId]]),
                RoleMapping.RoleNameOf(row.RoleId),
                new UserSummary(row.InviterId, row.InviterUsername.Value, row.InviterDisplayName.Value),
                row.InvitedAt)),
        ];
    }

    /// <summary>The project's members, highest role first, then by display name; the board lists them too.</summary>
    public static async Task<IReadOnlyList<MemberSummary>> ListMembersAsync(FloweDbContext db, Guid projectId, CancellationToken cancellationToken) =>
        [.. (await ReadMembersAsync(db, projectId, null, cancellationToken))
            .OrderByDescending(member => member.Role.ToDomain().Rank)
            .ThenBy(member => member.DisplayName, StringComparer.InvariantCultureIgnoreCase)
            .ThenBy(member => member.Username, StringComparer.Ordinal)];

    public static Person PersonOf(Guid id, Username username, DisplayName displayName, Guid? avatarFileId, Guid? avatarThumbnailFileId) =>
        new(
            id,
            username.Value,
            displayName.Value,
            avatarFileId is { } fileId && avatarThumbnailFileId is { } thumbnailFileId ? new Avatar(fileId, thumbnailFileId) : null);

    private static async Task<List<MemberSummary>> ReadMembersAsync(FloweDbContext db, Guid projectId, Guid? userId, CancellationToken cancellationToken)
    {
        var rows = await (
            from project in db.Projects.AsNoTracking()
            where project.Id == projectId
            from member in project.Members
            where userId == null || member.UserId == userId
            join user in db.Users.AsNoTracking() on member.UserId equals user.Id
            select new
            {
                user.Id,
                user.Username,
                user.DisplayName,
                user.AvatarFileId,
                user.AvatarThumbnailFileId,
                member.RoleId,
                member.JoinedAt,
            }).ToListAsync(cancellationToken);
        return
        [
            .. rows.Select(row =>
            {
                var role = ProjectRole.ById(row.RoleId);
                return new MemberSummary(
                    row.Id,
                    row.Username.Value,
                    row.DisplayName.Value,
                    PersonOf(row.Id, row.Username, row.DisplayName, row.AvatarFileId, row.AvatarThumbnailFileId).Avatar,
                    role.ToContract(),
                    role.CanBeAssigned,
                    row.JoinedAt);
            }),
        ];
    }

    private static PendingInvitation ToPendingInvitation(InvitationRow row) => new(
        row.Id,
        PersonOf(row.UserId, row.Username, row.DisplayName, row.AvatarFileId, row.AvatarThumbnailFileId),
        RoleMapping.RoleNameOf(row.RoleId),
        new UserSummary(row.InviterId, row.InviterUsername.Value, row.InviterDisplayName.Value),
        row.InvitedAt);

    private Task<List<InvitationRow>> ReadInvitationsAsync(Guid projectId, Guid? invitationId, CancellationToken cancellationToken) =>
        (from project in db.Projects.AsNoTracking()
         where project.Id == projectId
         from invitation in project.Invitations
         where invitationId == null || invitation.Id == invitationId
         join user in db.Users.AsNoTracking() on invitation.UserId equals user.Id
         join inviter in db.Users.AsNoTracking() on invitation.InvitedBy equals inviter.Id
         select new InvitationRow(
             invitation.Id,
             user.Id,
             user.Username,
             user.DisplayName,
             user.AvatarFileId,
             user.AvatarThumbnailFileId,
             invitation.RoleId,
             inviter.Id,
             inviter.Username,
             inviter.DisplayName,
             invitation.InvitedAt)).ToListAsync(cancellationToken);

    private sealed record InvitationRow(
        Guid Id,
        Guid UserId,
        Username Username,
        DisplayName DisplayName,
        Guid? AvatarFileId,
        Guid? AvatarThumbnailFileId,
        Guid RoleId,
        Guid InviterId,
        Username InviterUsername,
        DisplayName InviterDisplayName,
        DateTimeOffset InvitedAt);
}
