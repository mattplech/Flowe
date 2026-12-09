// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Members.ListOwnInvitations;

/// <summary>
/// The signed-in user's pending project invitations, newest first, for the home page and the
/// navigation menu (requirements §7.4, §13.2, §13.8). A small list, returned whole.
/// </summary>
public sealed record ListOwnInvitations : IQuery<IReadOnlyList<OwnInvitation>>, IUserRequest;
