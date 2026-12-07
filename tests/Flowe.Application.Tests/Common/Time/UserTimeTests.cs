// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Time;

namespace Flowe.Application.Tests.Common.Time;

/// <summary>Architecture, Time and time zones: output in the user's zone, input without an offset read in it.</summary>
public sealed class UserTimeTests
{
    private const string Prague = "Europe/Prague";

    [Fact]
    public void Shows_an_instant_with_the_zones_offset_at_that_instant()
    {
        UserTime.ToZone(new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero), Prague)
            .ShouldBe(new DateTimeOffset(2026, 1, 15, 13, 0, 0, TimeSpan.FromHours(1)));
        UserTime.ToZone(new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero), Prague).Offset
            .ShouldBe(TimeSpan.FromHours(2));
    }

    [Fact]
    public void Reads_a_local_time_in_the_users_zone() =>
        UserTime.FromLocal(new DateTime(2026, 12, 3, 23, 59, 0), Prague)
            .ShouldBe(new DateTimeOffset(2026, 12, 3, 23, 59, 0, TimeSpan.FromHours(1)));

    [Fact]
    public void Moves_a_time_that_doesnt_exist_to_the_first_valid_time_after_it() =>

        // Clocks jump from 02:00 to 03:00 on 29 March 2026.
        UserTime.FromLocal(new DateTime(2026, 3, 29, 2, 30, 0), Prague)
            .ShouldBe(new DateTimeOffset(2026, 3, 29, 3, 0, 0, TimeSpan.FromHours(2)));

    [Fact]
    public void Takes_the_earlier_of_a_time_that_occurs_twice() =>

        // Clocks fall back from 03:00 to 02:00 on 25 October 2026.
        UserTime.FromLocal(new DateTime(2026, 10, 25, 2, 30, 0), Prague)
            .ShouldBe(new DateTimeOffset(2026, 10, 25, 2, 30, 0, TimeSpan.FromHours(2)));
}
