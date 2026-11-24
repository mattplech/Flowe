// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Common.Authorization;

/// <summary>
/// The authorization decision: a pure function of the request's kind, its policy and the actor,
/// tested against rule tables copied from the requirements (ADR 0024). Each refusal reveals as
/// little as possible, so the checks run in a fixed order (architecture: Authorization).
/// </summary>
public static class AuthorizationRules
{
    /// <returns>Nothing when the request may run, otherwise why not.</returns>
    public static Error? Check(AuthorizationKind kind, OperationPolicy policy, Actor? actor, bool setupRequired)
    {
        // The System actor runs internal operations only, and only it runs them (ADR 0004).
        if (kind == AuthorizationKind.Internal || actor is { IsSystem: true })
        {
            return kind == AuthorizationKind.Internal && actor is { IsSystem: true } ? null : Errors.ChannelNotAllowed;
        }

        // Without a Super Admin nobody can sign in, so everything but setup waits for it.
        if (setupRequired && !policy.AvailableDuringSetup)
        {
            return Errors.SetupRequired;
        }

        if (kind == AuthorizationKind.User && actor?.UserId is null)
        {
            return Errors.Unauthenticated;
        }

        // Anonymous requests arrive without a credential, which only the web app sends.
        var channel = actor?.Channel ?? AccessChannel.Browser;
        return ChannelRules.Allows(policy.Category, channel) ? null : Errors.ChannelNotAllowed;
    }
}
