namespace Laneforge.Cli.Commands.Radar.Models;

internal sealed record RadarLaneOutput(
    string Name,
    string Kind,
    int AheadBy,
    int BehindBy,
    int FileCount,
    bool Dirty);
