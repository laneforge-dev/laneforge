namespace Laneforge.Agents.Claude;

internal sealed class ClaudeOptions
{
    public const string Section = "Laneforge:Agents:Claude";

    public TimeSpan StopTimeout { get; set; } = TimeSpan.FromSeconds(5);

    public TimeSpan UsageTimeout { get; set; } = TimeSpan.FromSeconds(30);

    public TimeSpan ProbeTimeout { get; set; } = TimeSpan.FromSeconds(4);
}
