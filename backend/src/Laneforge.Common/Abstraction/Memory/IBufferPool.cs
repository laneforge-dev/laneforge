using System.Buffers;

namespace Laneforge.Common.Abstraction.Memory;

public interface IBufferPool
{
    IPooledBuffer<T> Rent<T>(int capacity = 0);
    IPooledBuffer<T> Copy<T>(in ReadOnlySequence<T> sequence);
    IPooledBuffer<T> Copy<T>(ReadOnlySpan<T> items);
}
