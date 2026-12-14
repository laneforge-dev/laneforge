using System.Globalization;

namespace Laneforge.Agents.Common.UsageLimits;

internal static class UsageLimitLabels
{
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = 1440;
    private const int MinutesPerWeek = 10080;

    public static string Duration(int? minutes) => minutes switch
    {
        null or <= 0 => "Window",
        MinutesPerWeek => "Weekly",
        { } days when days % MinutesPerDay == 0 => $"{(days / MinutesPerDay).ToString(CultureInfo.InvariantCulture)}d",
        { } hours when hours % MinutesPerHour == 0 => $"{(hours / MinutesPerHour).ToString(CultureInfo.InvariantCulture)}h",
        { } other => $"{other.ToString(CultureInfo.InvariantCulture)}m"
    };

    public static string Window(int? minutes) => minutes switch
    {
        null or <= 0 => "Rolling window",
        { } days when days % MinutesPerDay == 0 => $"{(days / MinutesPerDay).ToString(CultureInfo.InvariantCulture)}-day window",
        { } hours when hours % MinutesPerHour == 0 => $"{(hours / MinutesPerHour).ToString(CultureInfo.InvariantCulture)}-hour window",
        { } other => $"{other.ToString(CultureInfo.InvariantCulture)}-minute window"
    };

    public static bool IsWeekly(int? minutes) => minutes >= MinutesPerWeek;
}
