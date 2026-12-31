using System;
using Shouldly;
using Xunit;

namespace Tevling.Utils;

public class ChallengePeriodTests
{
    [Fact]
    public void Period_should_cover_whole_days_across_daylight_saving_changes()
    {
        DateTimeOffset start = ChallengePeriod.GetStart(new DateOnly(2026, 10, 1), "Europe/Oslo");
        DateTimeOffset end = ChallengePeriod.GetEnd(new DateOnly(2026, 12, 31), "Europe/Oslo");

        start.EqualsExact(new DateTimeOffset(2026, 9, 30, 22, 0, 0, TimeSpan.Zero)).ShouldBeTrue();
        end.EqualsExact(new DateTimeOffset(2026, 12, 31, 23, 0, 0, TimeSpan.Zero)).ShouldBeTrue();
    }

    [Fact]
    public void Period_should_follow_the_given_time_zone()
    {
        ChallengePeriod.GetEnd(new DateOnly(2026, 12, 31), "America/New_York")
            .ShouldBe(new DateTimeOffset(2027, 1, 1, 5, 0, 0, TimeSpan.Zero));
    }

    [Theory]
    [InlineData("Europe/Oslo")]
    [InlineData("America/New_York")]
    [InlineData("Pacific/Auckland")]
    public void Dates_should_survive_a_round_trip(string timeZoneId)
    {
        DateOnly startDate = new(2026, 10, 1);
        DateOnly endDate = new(2026, 12, 31);

        ChallengePeriod.GetStartDate(ChallengePeriod.GetStart(startDate, timeZoneId), timeZoneId).ShouldBe(startDate);
        ChallengePeriod.GetEndDate(ChallengePeriod.GetEnd(endDate, timeZoneId), timeZoneId).ShouldBe(endDate);
    }

    [Fact]
    public void Start_should_be_first_valid_time_when_midnight_is_skipped()
    {
        // Daylight saving starts at midnight in Santiago on 2026-09-06, so the day begins at 01:00 (-03:00).
        ChallengePeriod.GetStart(new DateOnly(2026, 9, 6), "America/Santiago")
            .ShouldBe(new DateTimeOffset(2026, 9, 6, 4, 0, 0, TimeSpan.Zero));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Not/AZone")]
    public void Unknown_time_zone_should_fall_back_to_default(string? timeZoneId)
    {
        ChallengePeriod.NormalizeTimeZoneId(timeZoneId).ShouldBe("Europe/Oslo");
    }
}
