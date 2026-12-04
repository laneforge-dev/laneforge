namespace Laneforge.Host.Features.Settings.Models;

internal sealed record ToolProbeResult(bool Started, int ExitCode, string Output);
