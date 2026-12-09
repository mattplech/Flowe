// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Members.DeclineInvitation;

/// <summary>
/// The signed-in user declines one of their own invitations, which removes it without a
/// notification; the decline shows in the project's activity log (requirements §7.4).
/// </summary>
/// <param name="InvitationId">The invitation, which must be the user's own.</param>
public sealed record DeclineInvitation(Guid InvitationId) : ICommand<Unit>, IUserRequest;
