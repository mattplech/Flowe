// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Registration;
using Microsoft.Extensions.Configuration;

namespace Flowe.Infrastructure.Registration;

/// <summary>The registration mode of the server configuration (requirements §6.3, architecture: Configuration).</summary>
public sealed class RegistrationOptions
{
    public const string InviteOnly = "invite-only";
    public const string Open = "open";

    /// <summary><c>invite-only</c> (the default) or <c>open</c>; any other value stops the app at startup.</summary>
    [ConfigurationKeyName("FLOWE_REGISTRATION")]
    [AllowedValues(InviteOnly, Open, ErrorMessage = "FLOWE_REGISTRATION must be invite-only or open.")]
    public string Registration { get; init; } = InviteOnly;

    public RegistrationMode Mode => Registration == Open ? RegistrationMode.Open : RegistrationMode.InviteOnly;
}
