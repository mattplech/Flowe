// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Users;

namespace Flowe.Domain.Tests.Users;

public sealed class TimeZoneIdTests
{
    [Theory]
    [InlineData("Europe/Prague")]
    [InlineData("America/Los_Angeles")]
    [InlineData("Asia/Kolkata")]
    public void Accepts_IANA_time_zones(string value) => TimeZoneId.Check(value).ShouldBeNull();

    [Theory]
    [InlineData("Europe/Atlantis")]
    [InlineData("Central Europe Standard Time")]
    public void Refuses_unknown_zones_and_Windows_names(string value) =>
        TimeZoneId.Check(value)!.Code.ShouldBe("unknown_time_zone");
}
