// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Invites.ListInvites;

/// <summary>
/// The admin area's Invites section: active and used invite links (requirements §6.3). Small by
/// nature, so not paginated; each call is audited, as every use of a system permission is (§6.7).
/// </summary>
public sealed record ListInvites : IQuery<InviteList>, ISystemRequest;
