using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.Common.Memory;

internal sealed class PooledBuffer<T> : MemoryManager<T>, IPooledBuffer<T>
{
    private T[] _array;
    private int _length;
    private readonly BufferPool _owner;

    internal PooledBuffer(BufferPool owner, int capacity)
    {
        _owner = owner;
        _array = ArrayPool<T>.Shared.Rent(Math.Max(capacity, 256));
    }

    public int Length { get { GetArray(); return _length; } }
    public ReadOnlyMemory<T> Written => Memory[.._length];
    public ReadOnlySpan<T> WrittenSpan => GetArray().AsSpan(0, _length);

    public void Advance(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(_length + count, GetArray().Length);
        _length += count;
    }

    public Memory<T> GetMemory(int sizeHint = 0)
    {
        Ensure(sizeHint);
        return Memory[_length..];
    }

    public override Span<T> GetSpan()
    {
        ObjectDisposedException.ThrowIf(_array.Length == 0, this);
        return _array;
    }

    Span<T> IBufferWriter<T>.GetSpan(int sizeHint)
    {
        Ensure(sizeHint);
        return _array.AsSpan(_length);
    }

    public void Append(ReadOnlySpan<T> items)
    {
        items.CopyTo(((IBufferWriter<T>)this).GetSpan(items.Length));
        _length += items.Length;
    }

    public void Truncate(int length)
    {
        GetArray();
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, _length);
        _length = length;
    }

    public void Clear()
    {
        GetArray();
        _length = 0;
    }

    public override unsafe MemoryHandle Pin(int elementIndex = 0)
    {
        var array = GetArray();
        ArgumentOutOfRangeException.ThrowIfNegative(elementIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(elementIndex, array.Length);
        var handle = GCHandle.Alloc(array, GCHandleType.Pinned);
        return new MemoryHandle(Unsafe.Add<T>((void*)handle.AddrOfPinnedObject(), elementIndex), handle);
    }

    public override void Unpin()
    {
    }

    protected override void Dispose(bool disposing)
    {
        var array = Interlocked.Exchange(ref _array, []);
        if (array.Length == 0)
        {
            return;
        }

        ArrayPool<T>.Shared.Return(array, RuntimeHelpers.IsReferenceOrContainsReferences<T>());
        _length = 0;
        _owner.Returned();
    }

    private T[] GetArray()
    {
        ObjectDisposedException.ThrowIf(_array.Length == 0, this);
        return _array;
    }

    private void Ensure(int sizeHint)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sizeHint);
        var array = GetArray();
        var needed = checked(_length + Math.Max(sizeHint, 1));
        if (needed <= array.Length)
        {
            return;
        }

        var next = ArrayPool<T>.Shared.Rent(Math.Max(needed, checked(array.Length * 2)));
        array.AsSpan(0, _length).CopyTo(next);
        ArrayPool<T>.Shared.Return(array, RuntimeHelpers.IsReferenceOrContainsReferences<T>());
        _array = next;
    }
}
