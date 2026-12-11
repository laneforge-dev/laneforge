namespace Laneforge.Core.Agents.Observed.Options;

[Option]
internal sealed class ObservedSessionsOptions
{
    public bool Enabled { get; set; } = true;

    public TimeSpan ScanInterval { get; set; } = TimeSpan.FromSeconds(5);

    public TimeSpan ActiveWindow { get; set; } = TimeSpan.FromMinutes(2);

    public TimeSpan IdleWindow { get; set; } = TimeSpan.FromMinutes(30);

    public TimeSpan MaxAge { get; set; } = TimeSpan.FromDays(7);

    public TimeSpan ImportMaxAge { get; set; } = TimeSpan.FromDays(30);

    public int HeadReadBytes { get; set; } = 64 * 1024;

    public int HeadReadMaxBytes { get; set; } = 1024 * 1024;

    public int TailReadBytes { get; set; } = 64 * 1024;

    public int DetailsReadMaxBytes { get; set; } = 64 * 1024 * 1024;

    public string ClaudeHomePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".claude");

    public string CodexHomePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".codex");

    public string ClaudeProjectsPath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".claude",
        "projects");

    public string CodexSessionsPath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".codex",
        "sessions");
}
