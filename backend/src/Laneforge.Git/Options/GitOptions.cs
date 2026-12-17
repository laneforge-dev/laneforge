namespace Laneforge.Git.Options;

internal sealed class GitOptions
{
    public const string Section = "Laneforge:Git:Commands";

    public TimeSpan CommandTimeout { get; set; } = TimeSpan.FromMinutes(2);

    public TimeSpan NetworkTimeout { get; set; } = TimeSpan.FromMinutes(5);

    public TimeSpan ProbeTimeout { get; set; } = TimeSpan.FromSeconds(5);

    public TimeSpan[] LockRetryDelays { get; set; } =
        [TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(400), TimeSpan.FromMilliseconds(800)];

    public string? ExecutablePath { get; set; }

    public Dictionary<string, string> AdditionalEnvironment { get; set; } = [];
}
