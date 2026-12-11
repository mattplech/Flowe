// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Actors;

/// <summary>
/// On whose behalf an operation runs, and through which channel (requirements §5.3). Authentication
/// builds it from the credential; background jobs and the emergency command run as a System actor.
/// </summary>
/// <param name="UserId">The user, or none for the System actor.</param>
/// <param name="Channel">How the request reached Flowe, decided by its credential.</param>
/// <param name="ClientName">The token's or connection's name; for the System actor, which system.</param>
/// <param name="CredentialId">The session, token or connection the request carried.</param>
/// <param name="ReauthenticatedAt">When the user last confirmed their identity in this session (requirements §6.4).</param>
/// <param name="TimeZoneId">The user's IANA time zone, in which presentation code shows times (ADR 0021).</param>
public sealed record Actor(
    Guid? UserId,
    AccessChannel Channel,
    string? ClientName,
    Guid? CredentialId,
    DateTimeOffset? ReauthenticatedAt,
    string TimeZoneId)
{
    /// <summary>The actor of the background jobs (ADR 0020).</summary>
    public static Actor BackgroundJobs { get; } = System("System");

    public bool IsSystem => Channel == AccessChannel.System;

    public static Actor System(string name) => new(null, AccessChannel.System, name, null, null, "UTC");

    public static Actor BrowserSession(Guid userId, Guid sessionId, DateTimeOffset reauthenticatedAt, string timeZoneId) =>
        new(userId, AccessChannel.Browser, null, sessionId, reauthenticatedAt, timeZoneId);

    /// <summary>
    /// A demo user entering the sample data of demo mode (requirements §4.6): the user's own work in
    /// the browser, without a session, re-authenticated as of <paramref name="now"/>. Only the demo
    /// step at startup creates it; no credential produces it (ADR 0046).
    /// </summary>
    public static Actor DemoUser(Guid userId, DateTimeOffset now, string timeZoneId) =>
        new(userId, AccessChannel.Browser, null, null, now, timeZoneId);
}
