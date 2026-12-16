namespace Laneforge.Agents.Codex;

internal sealed class CodexOptions
{
    public const string Section = "Laneforge:Agents:Codex";

    public TimeSpan StopTimeout { get; set; } = TimeSpan.FromSeconds(5);

    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(30);

    public TimeSpan DaemonConnectTimeout { get; set; } = TimeSpan.FromSeconds(2);

    public bool UseDaemon { get; set; } = true;
}
