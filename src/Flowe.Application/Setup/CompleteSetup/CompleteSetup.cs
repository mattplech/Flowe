// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Users;

namespace Flowe.Application.Setup.CompleteSetup;

/// <summary>
/// Creates the first user as Super Admin, with the setup code from the log (requirements §6.2).
/// The time zone is the IANA zone the browser reports, the user's zone from then on (requirements
/// §13.3); the date format, clock and first day of the week are those of the browser's language,
/// or the defaults when left out. The new Super Admin then signs in. 2FA enrolment joins setup with step 8 of the
/// delivery plan.
/// </summary>
/// <remarks>The length attributes only publish the limits in the OpenAPI document; the validator checks them.</remarks>
public sealed record CompleteSetup(
    string SetupCode,
    [property: Length(Username.MinLength, Username.MaxLength)] string Username,
    [property: Length(DisplayName.MinLength, DisplayName.MaxLength)] string DisplayName,
    [property: Length(PasswordRules.MinLength, PasswordRules.MaxLength)] string Password,
    [property: Length(1, TimeZoneId.MaxLength)] string TimeZone,
    Common.Contracts.DateFormat? DateFormat = null,
    Common.Contracts.TimeFormat? TimeFormat = null,
    Common.Contracts.FirstDayOfWeek? FirstDayOfWeek = null)
    : ICommand<Unit>, IAnonymousRequest
{
    /// <summary>Keeps the setup code and the password out of anything that prints the request.</summary>
    public override string ToString() => $"{nameof(CompleteSetup)} {{ {nameof(Username)} = {Username} }}";
}
