// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Domain.Common;
using Flowe.Domain.Users;

namespace Flowe.Domain.Sessions;

/// <summary>
/// A browser session (ADR 0010). The cookie holds a random token; only its hash is stored here.
/// Sessions end 30 days after sign-in, however active they are.
/// </summary>
public sealed class Session : AggregateRoot
{
    public const int DeviceDescriptionMaxLength = 100;

    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    /// <summary>Last activity is written at most once a minute, so most requests write nothing.</summary>
    public static readonly TimeSpan ActivityPrecision = TimeSpan.FromMinutes(1);

    /// <summary>How long a confirmation of the user's identity counts for sensitive actions (requirements §6.4).</summary>
    public static readonly TimeSpan ReauthenticationWindow = TimeSpan.FromMinutes(15);

    /// <summary>For EF Core, which sets the properties itself.</summary>
    private Session()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    /// <summary>The hash of the token in the cookie, never the token itself.</summary>
    public string TokenHash { get; private set; } = "";

    /// <summary>Sent back in the X-CSRF-Token header of every state-changing request.</summary>
    public string CsrfToken { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset LastActivityAt { get; private set; }

    /// <summary>The last time the user confirmed their identity in this session (requirements §6.4).</summary>
    public DateTimeOffset ReauthenticatedAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public IPAddress? IpAddress { get; private set; }

    /// <summary>A readable description such as "Firefox on Windows", for the session list.</summary>
    public string DeviceDescription { get; private set; } = "";

    /// <summary>Signing in confirms the user's identity, so it counts as re-authentication.</summary>
    public static Session Start(
        Guid id,
        User user,
        string tokenHash,
        string csrfToken,
        IPAddress? ipAddress,
        string deviceDescription,
        DateTimeOffset now)
    {
        if (!user.CanSignIn)
        {
            throw new ArgumentException("Only active users can sign in.", nameof(user));
        }

        var session = new Session
        {
            Id = id,
            UserId = user.Id,
            TokenHash = tokenHash,
            CsrfToken = csrfToken,
            CreatedAt = now,
            ExpiresAt = now + Lifetime,
            LastActivityAt = now,
            ReauthenticatedAt = now,
            IpAddress = ipAddress,
            DeviceDescription = deviceDescription.Length > DeviceDescriptionMaxLength
                ? deviceDescription[..DeviceDescriptionMaxLength]
                : deviceDescription,
        };
        session.Raise(new UserSignedIn(user.Id, id));
        return session;
    }

    public bool IsValidAt(DateTimeOffset now) => RevokedAt is null && now < ExpiresAt;

    public bool IsActivityOutdatedAt(DateTimeOffset now) => now - LastActivityAt >= ActivityPrecision;

    /// <summary>Whether the user confirmed their identity recently enough for a sensitive action (requirements §6.4).</summary>
    public static bool IsRecentReauthentication(DateTimeOffset reauthenticatedAt, DateTimeOffset now) =>
        now - reauthenticatedAt < ReauthenticationWindow;

    /// <summary>The user confirmed their identity again, with their password or, from step 8 on, a 2FA code.</summary>
    public void Reauthenticate(DateTimeOffset now) => ReauthenticatedAt = now;

    /// <summary>Ending a session twice changes nothing; the first time counts.</summary>
    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
