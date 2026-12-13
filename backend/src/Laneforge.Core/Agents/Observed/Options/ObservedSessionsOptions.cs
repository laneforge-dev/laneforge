using System.ComponentModel.DataAnnotations;

#pragma warning disable IL2026

namespace Laneforge.Core.Agents.Observed.Options;

internal sealed class ObservedSessionsOptions
{
    public const string Section = nameof(ObservedSessionsOptions);

    public bool Enabled { get; set; } = true;

    [Range(typeof(TimeSpan), "00:00:00.001", "01:00:00")]
    public TimeSpan ScanInterval { get; set; } = TimeSpan.FromSeconds(5);

    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan ActiveWindow { get; set; } = TimeSpan.FromMinutes(2);

    [Range(typeof(TimeSpan), "00:00:01", "7.00:00:00")]
    public TimeSpan IdleWindow { get; set; } = TimeSpan.FromMinutes(30);

    [Range(typeof(TimeSpan), "00:00:01", "365.00:00:00")]
    public TimeSpan MaxAge { get; set; } = TimeSpan.FromDays(7);

    [Range(typeof(TimeSpan), "00:00:01", "365.00:00:00")]
    public TimeSpan ImportMaxAge { get; set; } = TimeSpan.FromDays(30);

    [Range(1, int.MaxValue)]
    public int HeadReadBytes { get; set; } = 64 * 1024;

    [Range(1, int.MaxValue)]
    public int HeadReadMaxBytes { get; set; } = 1024 * 1024;

    [Range(1, int.MaxValue)]
    public int TailReadBytes { get; set; } = 64 * 1024;

    [Range(1, int.MaxValue)]
    public int DetailsReadMaxBytes { get; set; } = 64 * 1024 * 1024;

    [Required]
    public string ClaudeHomePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".claude");

    [Required]
    public string CodexHomePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".codex");

    [Required]
    public string ClaudeProjectsPath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".claude",
        "projects");

    [Required]
    public string CodexSessionsPath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".codex",
        "sessions");
}

#pragma warning restore IL2026
