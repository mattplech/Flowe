// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Users;

namespace Flowe.Application.Accounts.Reauthenticate;

/// <summary>
/// Confirms the signed-in user's identity again, before a sensitive action (requirements §6.4).
/// Until 2FA arrives with step 8 of the delivery plan, the password is the only way.
/// </summary>
/// <remarks>The length attribute only publishes the limit in the OpenAPI document; the validator checks it.</remarks>
public sealed record Reauthenticate([property: MaxLength(PasswordRules.MaxLength)] string Password)
    : ICommand<Unit>, IUserRequest
{
    /// <summary>Keeps the password out of anything that prints the request.</summary>
    public override string ToString() => nameof(Reauthenticate);
}
