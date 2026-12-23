using System.Buffers;
using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.Testing.Fakes;

public sealed class CountingBufferPool : IBufferPool
{
    private int _outstanding;
    private int _totalRented;

    public int Outstanding => Volatile.Read(ref _outstanding);
    public int TotalRented => Volatile.Read(ref _totalRented);

    public IPooledBuffer<T> Rent<T>(int capacity = 0)
    {
        Interlocked.Increment(ref _outstanding);
        Interlocked.Increment(ref _totalRented);
        return new CountingPooledBuffer<T>(capacity, Returned);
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

    private void Returned() => Interlocked.Decrement(ref _outstanding);
}
