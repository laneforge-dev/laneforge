using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.Common.UnitTests.Runtime;

internal readonly record struct TestCacheKey(string Name) : ICacheKey<string>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("test.keys") { Lifetime = TimeSpan.FromMinutes(1), MaxBytes = 5 };

    public RuntimeCacheOptions Options => CacheOptions;

    public long SizeOf(string value) => value.Length;
}
