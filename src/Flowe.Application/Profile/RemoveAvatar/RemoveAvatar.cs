// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Common.Requests;

namespace Flowe.Application.Profile.RemoveAvatar;

/// <summary>Removes the user's avatar; their initials stand in again (requirements §6.1). Without an avatar, nothing changes.</summary>
public sealed record RemoveAvatar : ICommand<CurrentUser>, IUserRequest;
