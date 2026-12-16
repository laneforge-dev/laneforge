using System.Globalization;

namespace Laneforge.Agents.Models.UsageLimits;

internal static class UsageLimitLabels
{
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = 1440;
    private const int MinutesPerWeek = 10080;

    public static string Of(UsageLimitWindow window) => window.Kind switch
    {
        UsageLimitWindowKind.Session => Window(window.WindowMinutes),
        UsageLimitWindowKind.Weekly => window.WindowMinutes is null || IsWeekly(window.WindowMinutes) ? "Weekly" : Duration(window.WindowMinutes),
        UsageLimitWindowKind.WeeklyModel => window.Scope is { } model ? $"Weekly · {model}" : "Weekly",
        UsageLimitWindowKind.ExtraUsage => "Extra usage",
        UsageLimitWindowKind.Spend => "Spend limit",
        _ => window.Scope is { } scope
            ? window.WindowMinutes is null ? scope : $"{scope} · {Duration(window.WindowMinutes)}"
            : Window(window.WindowMinutes)
    };

    private static string Duration(int? minutes) => minutes switch
    {
        null or <= 0 => "Window",
        MinutesPerWeek => "Weekly",
        { } days when days % MinutesPerDay == 0 => $"{(days / MinutesPerDay).ToString(CultureInfo.InvariantCulture)}d",
        { } hours when hours % MinutesPerHour == 0 => $"{(hours / MinutesPerHour).ToString(CultureInfo.InvariantCulture)}h",
        { } other => $"{other.ToString(CultureInfo.InvariantCulture)}m"
    };

    private static string Window(int? minutes) => minutes switch
    {
        null or <= 0 => "Rolling window",
        { } days when days % MinutesPerDay == 0 => $"{(days / MinutesPerDay).ToString(CultureInfo.InvariantCulture)}-day window",
        { } hours when hours % MinutesPerHour == 0 => $"{(hours / MinutesPerHour).ToString(CultureInfo.InvariantCulture)}-hour window",
        { } other => $"{other.ToString(CultureInfo.InvariantCulture)}-minute window"
    };

    public static bool IsWeekly(int? minutes) => minutes >= MinutesPerWeek;
}
