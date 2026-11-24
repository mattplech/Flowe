// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Actors;

/// <summary>The actor of the current request, or none for anonymous requests such as signing in.</summary>
public interface IActorContext
{
    Actor? Actor { get; }
}
