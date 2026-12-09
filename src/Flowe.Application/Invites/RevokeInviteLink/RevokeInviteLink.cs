// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Invites.RevokeInviteLink;

/// <summary>Revokes an unused invite link, which deletes it (requirements §6.3). The web app asks for confirmation first.</summary>
public sealed record RevokeInviteLink(Guid InviteLinkId) : ICommand<Unit>, ISystemRequest;
