namespace Laneforge.Contracts.Diagnostics.Models;

public sealed record MetricValue(
    string Meter,
    string Name,
    string? Unit,
    IReadOnlyDictionary<string, string> Tags,
    long Count,
    double Sum,
    double Last);
