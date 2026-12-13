using System.ComponentModel.DataAnnotations;
using Laneforge.Contracts.Features.LiveSessions;

#pragma warning disable IL2026

namespace Laneforge.Host.Features.LiveSessions.Options;

internal sealed class LiveSessionOptions
{
    public const string Section = nameof(LiveSessionOptions);

    [Required]
    public string DiscoveryFilePath { get; set; } = DiscoveryFile.ResolvePath();

    [Range(typeof(TimeSpan), "00:00:01", "01:00:00")]
    public TimeSpan PendingInputTimeout { get; set; } = TimeSpan.FromMinutes(9);

    [Range(typeof(TimeSpan), "00:00:01", "01:00:00")]
    public TimeSpan WaitTimeout { get; set; } = TimeSpan.FromSeconds(50);
}

#pragma warning restore IL2026
