namespace Tevling.Utils;

/// <summary>
/// Converts between the dates chosen for a challenge and the points in time it starts and ends.
/// A challenge covers whole days in its own time zone. The end is exclusive, i.e. the start of the day after
/// the end date. All points in time are in UTC, since the database compares the clock time without considering
/// the offset.
/// </summary>
public static class ChallengePeriod
{
    public const string DefaultTimeZoneId = "Europe/Oslo";

    public static DateTimeOffset GetStart(DateOnly startDate, string timeZoneId)
    {
        return GetStartOfDay(startDate, timeZoneId);
    }

    public static DateTimeOffset GetEnd(DateOnly endDate, string timeZoneId)
    {
        return GetStartOfDay(endDate.AddDays(1), timeZoneId);
    }

    public static DateOnly GetStartDate(DateTimeOffset start, string timeZoneId)
    {
        return GetDate(start, timeZoneId);
    }

    public static DateOnly GetEndDate(DateTimeOffset end, string timeZoneId)
    {
        return GetDate(end.AddTicks(-1), timeZoneId);
    }

    public static DateOnly GetDate(DateTimeOffset time, string timeZoneId)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, GetTimeZone(timeZoneId)).DateTime);
    }

    public static TimeSpan GetUtcOffset(DateTimeOffset time, string timeZoneId)
    {
        return GetTimeZone(timeZoneId).GetUtcOffset(time);
    }

    public static string NormalizeTimeZoneId(string? timeZoneId)
    {
        return !string.IsNullOrWhiteSpace(timeZoneId) && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _)
            ? timeZoneId
            : DefaultTimeZoneId;
    }

    private static TimeZoneInfo GetTimeZone(string timeZoneId)
    {
        return TimeZoneInfo.FindSystemTimeZoneById(NormalizeTimeZoneId(timeZoneId));
    }

    private static DateTimeOffset GetStartOfDay(DateOnly date, string timeZoneId)
    {
        TimeZoneInfo timeZone = GetTimeZone(timeZoneId);
        DateTime time = date.ToDateTime(TimeOnly.MinValue);

        // Some time zones skip midnight when daylight saving time starts.
        while (timeZone.IsInvalidTime(time)) time = time.AddMinutes(15);

        // Use the first occurrence if midnight happens twice.
        TimeSpan offset = timeZone.IsAmbiguousTime(time)
            ? timeZone.GetAmbiguousTimeOffsets(time).Max()
            : timeZone.GetUtcOffset(time);

        return new DateTimeOffset(time, offset).ToUniversalTime();
    }
}
