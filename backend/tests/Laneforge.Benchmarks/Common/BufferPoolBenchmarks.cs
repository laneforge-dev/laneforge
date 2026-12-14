using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using Laneforge.Common.Memory;

namespace Laneforge.Benchmarks.Common;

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

    [Benchmark(Baseline = true)]
    public void NewArray()
    {
        var buffer = new byte[Size];
        _source.CopyTo(buffer, 0);
        _consumer.Consume(buffer[^1]);
    }
}
