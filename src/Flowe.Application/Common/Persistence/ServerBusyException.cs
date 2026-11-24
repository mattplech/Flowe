// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Persistence;

/// <summary>
/// The server can't take on this work now: a row lock wasn't granted within the lock timeout, or
/// a queue of expensive work is full. The pipeline answers <c>server.busy</c> (ADR 0007, ADR 0018).
/// </summary>
public sealed class ServerBusyException : Exception
{
    /// <summary>What clients are told to wait when nothing more precise is known.</summary>
    public static readonly TimeSpan DefaultRetryAfter = TimeSpan.FromSeconds(5);

    public ServerBusyException()
        : this("The server is busy.")
    {
    }

    public ServerBusyException(string message)
        : base(message)
    {
    }

    public ServerBusyException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public TimeSpan RetryAfter { get; init; } = DefaultRetryAfter;
}
