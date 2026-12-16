using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.Common.UnitTests.Runtime;

internal readonly record struct TestCacheKey(string Name) : ICacheKey<string>
{
    public static RuntimeCacheOptions Options { get; } = new("test.keys") { Lifetime = TimeSpan.FromMinutes(1), MaxBytes = 5 };

    public static long SizeOf(string value) => value.Length;
}
