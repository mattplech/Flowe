// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;

namespace Flowe.Application.Common.Actors;

/// <summary>
/// Where a request came from. Audit entries of operations without an actor, such as signing in,
/// identify the requester by it (requirements §5.3). Both are empty for background jobs.
/// </summary>
public interface IRequestContext
{
    IPAddress? IpAddress { get; }

    string? UserAgent { get; }
}
