namespace Laneforge.Core.Agents.Codex;

[Option]
internal sealed class CodexOptions
{
    public string? ExecutablePath { get; set; }

    public TimeSpan StopTimeout { get; set; } = TimeSpan.FromSeconds(5);

    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(30);
}
