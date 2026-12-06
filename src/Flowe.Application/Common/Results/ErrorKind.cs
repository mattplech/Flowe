// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Results;

/// <summary>
/// What kind of failure an error is. Presentation code maps the kind to a transport status, e.g.
/// HTTP 409 for <see cref="Conflict"/> (architecture: Application core, Results and errors).
/// </summary>
public enum ErrorKind
{
    Validation,
    Unauthenticated,
    Forbidden,
    ChannelNotAllowed,
    NotFound,
    Conflict,

    /// <summary>A field edit made on an older version (requirements §9.1); the error carries the current state.</summary>
    ConcurrencyConflict,
    RateLimited,
    Busy,

    /// <summary>A bug or an infrastructure failure: never caused by the request, never explained to the caller.</summary>
    Unexpected,
}
