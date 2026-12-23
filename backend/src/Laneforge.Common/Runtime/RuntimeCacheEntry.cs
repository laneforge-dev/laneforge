namespace Laneforge.Common.Runtime;

internal sealed record RuntimeCacheEntry<TValue>(TValue Value, DateTimeOffset Created, long Size);
