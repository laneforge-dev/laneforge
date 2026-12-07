namespace Laneforge.Core.Agents.ClaudeCode;

[Option]
internal sealed class ClaudeCodeOptions
{
    public string? ExecutablePath { get; set; }

    public TimeSpan StopTimeout { get; set; } = TimeSpan.FromSeconds(5);

    public TimeSpan UsageTimeout { get; set; } = TimeSpan.FromSeconds(30);
}
