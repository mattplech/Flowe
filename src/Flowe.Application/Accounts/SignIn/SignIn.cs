// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Common.Requests;
using Flowe.Domain.Users;

namespace Flowe.Application.Accounts.SignIn;

/// <summary>Signs in with a username and password (requirements §6.4). Any failure gives the same generic error.</summary>
/// <remarks>The length attributes only publish the limits in the OpenAPI document; the validator checks them.</remarks>
public sealed record SignIn(
    [property: MaxLength(Username.MaxLength)] string Username,
    [property: MaxLength(PasswordRules.MaxLength)] string Password)
    : ICommand<SignedIn>, IAnonymousRequest
{
    /// <summary>Keeps the password out of anything that prints the request.</summary>
    public override string ToString() => $"{nameof(SignIn)} {{ {nameof(Username)} = {Username} }}";
}
