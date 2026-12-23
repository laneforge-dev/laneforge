namespace Laneforge.Agents.Common.Observed;

internal sealed class ObservedOptions
{
    public const string Section = "Laneforge:Agents:Observed";

    public TimeSpan MaxAge { get; set; } = TimeSpan.FromDays(7);

    public TimeSpan ImportMaxAge { get; set; } = TimeSpan.FromDays(30);

    public int ChunkBytes { get; set; } = 64 * 1024;

    public int MaxReadBytes { get; set; } = 4 * 1024 * 1024;

    public int MaxLineBytes { get; set; } = 4 * 1024 * 1024;

    public int HeadReadBytes { get; set; } = 64 * 1024;

    public int HeadReadMaxBytes { get; set; } = 1024 * 1024;

    public int TailReadBytes { get; set; } = 64 * 1024;

    public int DetailsReadMaxBytes { get; set; } = 64 * 1024 * 1024;
}
