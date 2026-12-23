using System.Buffers;

namespace Laneforge.Common.Abstraction.Memory;

public interface IPooledBuffer<T> : IBufferWriter<T>, IDisposable
{
    int Length { get; }
    ReadOnlyMemory<T> Written { get; }
    ReadOnlySpan<T> WrittenSpan { get; }
    void Append(ReadOnlySpan<T> items);
    void Truncate(int length);
    void Clear();
}
