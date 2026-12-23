namespace Laneforge.Server.Diagnostics;

internal readonly record struct MetricKey(string Meter, string Name, string Tags);
