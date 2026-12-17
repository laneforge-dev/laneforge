namespace Laneforge.App.Settings.Models;

internal sealed record AgentEntrySettings
{
    public string? ExecutablePath { get; init; }
    public string? HomePath { get; init; }
}
