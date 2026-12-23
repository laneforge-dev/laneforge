namespace Laneforge.Common.Runtime;

public sealed record RuntimeCacheOptions(string Name)
{
    public TimeSpan? Lifetime { get; init; }
    public int? MaxEntries { get; init; }
    public long? MaxBytes { get; init; }
}
