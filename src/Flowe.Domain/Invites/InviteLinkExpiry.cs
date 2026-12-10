// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Frozen;
using Flowe.Domain.Common;

namespace Flowe.Domain.Invites;

/// <summary>How long an invite link stays usable: 1, 3, 7, 14 or 30 days, 7 by default (requirements §6.3).</summary>
public sealed record InviteLinkExpiry
{
    public const int DefaultDays = 7;

    public static IReadOnlyList<int> AllowedDays { get; } = [1, 3, 7, 14, 30];

    public static DomainError NotAllowed { get; } = new("not_allowed", "Choose 1, 3, 7, 14 or 30 days.");

    private static readonly FrozenSet<int> Allowed = AllowedDays.ToFrozenSet();

    private InviteLinkExpiry(int days) => Days = days;

    public static InviteLinkExpiry Default { get; } = new(DefaultDays);

    public int Days { get; }

    public TimeSpan Duration => TimeSpan.FromDays(Days);

    public static DomainError? Check(int days) => Allowed.Contains(days) ? null : NotAllowed;

    /// <summary>Creates an expiry from a number of days that has passed <see cref="Check"/>.</summary>
    public static InviteLinkExpiry Create(int days) =>
        Check(days) is { } error
            ? throw new ArgumentException($"Not an invite link expiry: {error.Message}", nameof(days))
            : new InviteLinkExpiry(days);
}
