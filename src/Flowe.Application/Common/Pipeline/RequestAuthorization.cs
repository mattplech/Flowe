// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Results;
using Flowe.Application.Setup;

namespace Flowe.Application.Common.Pipeline;

internal static class RequestAuthorization
{
    public static Error? Check(Type requestType, PolicyRegistry policies, IActorContext actorContext, SetupMode setupMode)
    {
        var kind = AuthorizationKind.Of(requestType)
            ?? throw new InvalidOperationException($"{requestType.Name} declares no authorization kind, or several (ADR 0003).");
        return AuthorizationRules.Check(kind, policies.For(requestType), actorContext.Actor, setupMode.IsActive);
    }
}
