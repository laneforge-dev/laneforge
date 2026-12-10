namespace Laneforge.Core.Agents.Observed.Options;

[Option]
internal sealed class ObservedSessionsOptions
{
    public bool Enabled { get; set; } = true;

    public TimeSpan ScanInterval { get; set; } = TimeSpan.FromSeconds(5);

    public TimeSpan ActiveWindow { get; set; } = TimeSpan.FromMinutes(2);

    public TimeSpan IdleWindow { get; set; } = TimeSpan.FromMinutes(30);

    public TimeSpan MaxAge { get; set; } = TimeSpan.FromDays(7);

    public string ClaudeProjectsPath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".claude",
        "projects");

    public string CodexSessionsPath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".codex",
        "sessions");
}
