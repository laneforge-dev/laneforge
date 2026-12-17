namespace Laneforge.App.Live;

internal sealed class LiveOptions
{
    public const string Section = "Laneforge:App:Live";

    public TimeSpan PendingInputTimeout { get; set; } = TimeSpan.FromMinutes(9);

    public TimeSpan WaitTimeout { get; set; } = TimeSpan.FromSeconds(50);

    public TimeSpan ActiveWindow { get; set; } = TimeSpan.FromMinutes(2);
}
