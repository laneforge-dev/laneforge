namespace Laneforge.Common.Executables;

internal readonly record struct ExecutableCacheEntry(ExecutableLookup Lookup, DateTimeOffset Expires);
