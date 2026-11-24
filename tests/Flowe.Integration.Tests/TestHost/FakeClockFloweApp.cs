// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Extensions.Time.Testing;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>An app whose clock the tests move forward: session expiry, job intervals (ADR 0024).</summary>
public sealed class FakeClockFloweApp(PostgresServer postgres) : FloweApp(postgres)
{
    /// <summary>Starts at the real time, so the cookies the app sets aren't already expired for the HTTP client.</summary>
    public FakeTimeProvider FakeClock { get; } = new(TimeProvider.System.GetUtcNow());

    protected override TimeProvider? Clock => FakeClock;
}
