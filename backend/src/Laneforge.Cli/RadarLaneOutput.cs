namespace Laneforge.Cli;

internal sealed record RadarLaneOutput(
    string Name,
    string Kind,
    int AheadBy,
    int BehindBy,
    int FileCount,
    bool Dirty);
