namespace Laneforge.Host.Features.Settings.Options;

[Option]
internal sealed class GitHubCliOptions
{
    public const string ExecutableName = "gh";

    public string? ExecutablePath { get; set; }

    public TimeSpan ProbeTimeout { get; set; } = TimeSpan.FromSeconds(5);
}
