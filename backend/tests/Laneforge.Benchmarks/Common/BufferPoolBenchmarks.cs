using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using Laneforge.Common.Memory;

namespace Laneforge.Benchmarks.Common;

[NewInIssue(73)]
[Scenario("Buffer pool", "BufferPool.Rent + PooledBuffer.Append", 73, "69/73-f3-common-building-blocks", "one 64 KiB copy into a rented buffer per operation")]
public class BufferPoolBenchmarks : BenchmarkBase
{
    private const int Size = 64 * 1024;
    private readonly BufferPool _pool = new();
    private readonly Consumer _consumer = new();
    private byte[] _source = null!;

    [GlobalSetup]
    public void Setup() => _source = GC.AllocateUninitializedArray<byte>(Size);

    [Benchmark]
    public void RentAppendDispose()
    {
        using var buffer = _pool.Rent<byte>(Size);
        buffer.Append(_source);
        _consumer.Consume(buffer.WrittenSpan[^1]);
    }
}
