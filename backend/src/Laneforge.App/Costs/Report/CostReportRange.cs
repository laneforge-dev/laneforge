namespace Laneforge.App.Costs.Report;

internal readonly record struct CostReportRange(DateTimeOffset From, DateTimeOffset To, DateTimeOffset PreviousFrom, TimeSpan UtcOffset)
{
    public const int DefaultDays = 30;
    public static readonly TimeSpan HourlyRange = TimeSpan.FromDays(1);

    public bool Hourly => To - From <= HourlyRange;

    public static CostReportRange Create(DateTimeOffset? from, DateTimeOffset? to, int timeZoneOffsetMinutes, DateTimeOffset now)
    {
        var end = to ?? now;
        var start = from ?? end.AddDays(-DefaultDays);
        return new CostReportRange(start, end, start - (end - start), TimeSpan.FromMinutes(timeZoneOffsetMinutes));
    }
}
