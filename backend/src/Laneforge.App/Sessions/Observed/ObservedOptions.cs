namespace Laneforge.App.Sessions.Observed;

internal sealed class ObservedOptions
{
    public const string Section = "Laneforge:App:Observed";

    public TimeSpan ScanInterval { get; set; } = TimeSpan.FromSeconds(5);

    public TimeSpan ActiveWindow { get; set; } = TimeSpan.FromMinutes(2);

    public TimeSpan IdleWindow { get; set; } = TimeSpan.FromMinutes(30);

    public TimeSpan MaxAge { get; set; } = TimeSpan.FromDays(7);

    public TimeSpan ImportMaxAge { get; set; } = TimeSpan.FromDays(30);
}
