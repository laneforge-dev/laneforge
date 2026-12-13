using System.ComponentModel.DataAnnotations;

#pragma warning disable IL2026

namespace Laneforge.Core.Agents.Claude;

internal sealed class ClaudeCodeOptions
{
    public const string Section = nameof(ClaudeCodeOptions);

    public string? ExecutablePath { get; set; }

    [Range(typeof(TimeSpan), "00:00:01", "00:05:00")]
    public TimeSpan StopTimeout { get; set; } = TimeSpan.FromSeconds(5);

    [Range(typeof(TimeSpan), "00:00:01", "00:10:00")]
    public TimeSpan UsageTimeout { get; set; } = TimeSpan.FromSeconds(30);
}

#pragma warning restore IL2026
