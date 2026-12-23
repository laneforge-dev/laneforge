namespace Laneforge.App.Tasks.Retention;

internal static class TaskRetention
{
    public static readonly TimeSpan KeepClosed = TimeSpan.FromDays(14);
    public static readonly TimeSpan KeepDeleted = TimeSpan.FromDays(14);
    public static readonly TimeSpan Interval = TimeSpan.FromHours(1);
    public const int BatchSize = 200;
}
