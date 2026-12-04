namespace Laneforge.Cli.Features.Radar.Models;

internal sealed record RadarLaneOutput(
    string Name,
    string Kind,
    int AheadBy,
    int BehindBy,
    int FileCount,
    bool Dirty);
