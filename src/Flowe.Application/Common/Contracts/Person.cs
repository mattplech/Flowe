// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Contracts;

/// <summary>
/// A user where people are listed, as in member lists and among a task's assignees: the display
/// name, the username that tells two people with the same display name apart (requirements §6.1),
/// and the avatar, if any.
/// </summary>
public sealed record Person(Guid Id, string Username, string DisplayName, Avatar? Avatar);
