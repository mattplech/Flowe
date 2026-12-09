// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Registration;

/// <summary>Who may create an account (requirements §6.3), set by the operator through <c>FLOWE_REGISTRATION</c>.</summary>
public enum RegistrationMode
{
    /// <summary>Only with a usable invite link. The default.</summary>
    InviteOnly,

    /// <summary>Anyone who can reach the app; invite links keep working.</summary>
    Open,
}

/// <summary>The registration mode of the server configuration, which no user can change in the app.</summary>
public sealed record RegistrationSettings(RegistrationMode Mode);
