// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Common.Requests;
using Flowe.Domain.Users;

namespace Flowe.Application.Profile.UpdateProfile;

/// <summary>
/// Changes the user's display name, which everyone they work with sees (requirements §6.1). The
/// username can't be changed here; users with ManageUsers change it in the admin area.
/// </summary>
/// <remarks>The length attribute only publishes the limits in the OpenAPI document; the validator checks them.</remarks>
public sealed record UpdateProfile(
    [property: Length(DisplayName.MinLength, DisplayName.MaxLength)] string DisplayName)
    : ICommand<CurrentUser>, IUserRequest;
