// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Actors;

/// <summary>
/// Holds the actor of one request or job run, one instance per scope. Whoever establishes who is
/// acting sets it once: the authentication handlers for requests, the job scheduler for jobs.
/// </summary>
public sealed class ActorContext : IActorContext
{
    public Actor? Actor { get; private set; }

    public void Set(Actor actor)
    {
        if (Actor is not null)
        {
            throw new InvalidOperationException("The actor of a request is set once.");
        }

        Actor = actor;
    }
}
