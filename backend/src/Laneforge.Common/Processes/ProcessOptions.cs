using System.ComponentModel.DataAnnotations;

namespace Laneforge.Common.Processes;

internal sealed class ProcessOptions
{
    public const string Section = "Laneforge:Common:Processes";
    [Range(1024, 256 * 1024 * 1024)] public int MaxLineBytes { get; set; } = 16 * 1024 * 1024;
    [Range(256, 1024 * 1024)] public int StandardErrorTailBytes { get; set; } = 8 * 1024;
    public TimeSpan StopGrace { get; set; } = TimeSpan.FromSeconds(5);
    public string? InterruptHelperPath { get; set; }
}
