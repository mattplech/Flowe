// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Requests;

namespace Flowe.Application.Profile.UpdatePreferences;

/// <summary>
/// Changes the user's regional settings, which apply at once, on every device
/// (requirements §13.3). A field left out stays as it is. The time zone also decides the times
/// the REST API and MCP write for the user (ADR 0021).
/// </summary>
/// <remarks>The length attribute only publishes the limit in the OpenAPI document; the validator checks it.</remarks>
public sealed record UpdatePreferences(
    [property: Length(1, Domain.Users.TimeZoneId.MaxLength)] string? TimeZone = null,
    DateFormat? DateFormat = null,
    TimeFormat? TimeFormat = null,
    FirstDayOfWeek? FirstDayOfWeek = null)
    : ICommand<CurrentUser>, IUserRequest;
