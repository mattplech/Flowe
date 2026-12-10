// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Users;

namespace Flowe.Application.Registration.Register;

/// <summary>
/// Creates an account with the User role (requirements §6.3): with a usable invite link, which it
/// uses up, or without one while registration is open. The time zone is the IANA zone the browser
/// reports (requirements §13.3), and the date format, clock and first day of the week are those of
/// the browser's language; left out, they take the defaults. <c>InviteToken</c> is the token from the invite link, if the page
/// was opened with one. The new user then signs in.
/// </summary>
/// <remarks>The length attributes only publish the limits in the OpenAPI document; the validator checks them.</remarks>
public sealed record Register(
    [property: Length(Username.MinLength, Username.MaxLength)] string Username,
    [property: Length(DisplayName.MinLength, DisplayName.MaxLength)] string DisplayName,
    [property: Length(PasswordRules.MinLength, PasswordRules.MaxLength)] string Password,
    [property: Length(1, TimeZoneId.MaxLength)] string TimeZone,
    string? InviteToken = null,
    Common.Contracts.DateFormat? DateFormat = null,
    Common.Contracts.TimeFormat? TimeFormat = null,
    Common.Contracts.FirstDayOfWeek? FirstDayOfWeek = null)
    : ICommand<Unit>, IAnonymousRequest
{
    /// <summary>Keeps the password and the invite token out of anything that prints the request.</summary>
    public override string ToString() => $"{nameof(Register)} {{ {nameof(Username)} = {Username} }}";
}
