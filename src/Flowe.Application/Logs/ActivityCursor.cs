// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;

namespace Flowe.Application.Logs;

/// <summary>
/// Where a page of activity entries continues: after the entry with this time and ID, in the
/// order newest first. Clients pass it on as it is; its form isn't part of the API.
/// </summary>
public sealed record ActivityCursor(DateTimeOffset OccurredAt, Guid Id)
{
    private const char Separator = '_';

    public static ActivityCursor After(ActivityLogEntry entry) => new(entry.OccurredAt, entry.Id);

    /// <summary>The cursor a client sent; none when it isn't one this server handed out.</summary>
    public static ActivityCursor? TryParse(string? value)
    {
        var parts = value?.Split(Separator);
        return parts is [var ticks, var id]
            && long.TryParse(ticks, NumberStyles.None, CultureInfo.InvariantCulture, out var utcTicks)
            && utcTicks is >= 0 and <= 3_155_378_975_999_999_999
            && Guid.TryParseExact(id, "N", out var entryId)
                ? new ActivityCursor(new DateTimeOffset(utcTicks, TimeSpan.Zero), entryId)
                : null;
    }

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{OccurredAt.UtcTicks}{Separator}{Id:N}");
}
