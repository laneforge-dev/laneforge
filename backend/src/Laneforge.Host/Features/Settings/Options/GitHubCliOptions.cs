using System.ComponentModel.DataAnnotations;

#pragma warning disable IL2026

namespace Laneforge.Host.Features.Settings.Options;

internal sealed class GitHubCliOptions
{
    public const string Section = nameof(GitHubCliOptions);
    public const string ExecutableName = "gh";

    public string? ExecutablePath { get; set; }

    [Range(typeof(TimeSpan), "00:00:01", "00:10:00")]
    public TimeSpan ProbeTimeout { get; set; } = TimeSpan.FromSeconds(5);
}

#pragma warning restore IL2026
