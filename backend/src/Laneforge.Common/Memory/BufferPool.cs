using System.Buffers;
using Laneforge.Common.Abstraction.Memory;
using Laneforge.Common.Metrics;

namespace Laneforge.Common.Memory;

[SingletonService(typeof(IBufferPool))]
internal sealed class BufferPool : IBufferPool
{
    public IPooledBuffer<T> Rent<T>(int capacity = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
        CommonMetrics.BuffersOutstanding.Add(1);
        return new PooledBuffer<T>(this, capacity);
    }

    public IPooledBuffer<T> Copy<T>(in ReadOnlySequence<T> sequence)
    {
        var buffer = Rent<T>(checked((int)sequence.Length));
        foreach (var segment in sequence)
        {
            buffer.Append(segment.Span);
        }

        return buffer;
    }

    public IPooledBuffer<T> Copy<T>(ReadOnlySpan<T> items)
    {
        var buffer = Rent<T>(items.Length);
        buffer.Append(items);
        return buffer;
    }

    internal void Returned() => CommonMetrics.BuffersOutstanding.Add(-1);
}
