namespace Tevling.Services;

public interface IBrowserTime
{
    Task<DateTimeOffset> ConvertToLocal(DateTimeOffset dt, CancellationToken ct = default);

    /// <summary>Gets the IANA ID of the browser's time zone, or null if it is unknown.</summary>
    Task<string?> GetTimeZoneId(CancellationToken ct = default);
}
