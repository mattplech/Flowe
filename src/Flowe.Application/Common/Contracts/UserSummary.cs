// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Contracts;

/// <summary>
/// A user as other users see them: the display name, and the username that tells two people with
/// the same display name apart (requirements §6.1).
/// </summary>
public sealed record UserSummary(Guid Id, string Username, string DisplayName);
