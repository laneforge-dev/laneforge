using System.Buffers;
using System.Runtime.CompilerServices;
using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.Testing.Fakes;

internal sealed class CountingPooledBuffer<T>(int capacity, Action returned) : IPooledBuffer<T>
{
    private T[] _array = ArrayPool<T>.Shared.Rent(Math.Max(capacity, 256));
    private int _length;
    private int _disposed;

    public int Length { get { ThrowIfDisposed(); return _length; } }
    public ReadOnlyMemory<T> Written { get { ThrowIfDisposed(); return _array.AsMemory(0, _length); } }
    public ReadOnlySpan<T> WrittenSpan { get { ThrowIfDisposed(); return _array.AsSpan(0, _length); } }

    public void Advance(int count)
    {
        ThrowIfDisposed();
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(_length + count, _array.Length);
        _length += count;
    }

    public Memory<T> GetMemory(int sizeHint = 0)
    {
        Ensure(sizeHint);
        return _array.AsMemory(_length);
    }

    public Span<T> GetSpan(int sizeHint = 0)
    {
        Ensure(sizeHint);
        return _array.AsSpan(_length);
    }

    public void Append(ReadOnlySpan<T> items)
    {
        items.CopyTo(GetSpan(items.Length));
        _length += items.Length;
    }

    public void Truncate(int length)
    {
        ThrowIfDisposed();
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, _length);
        _length = length;
    }

    public void Clear()
    {
        ThrowIfDisposed();
        _length = 0;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        var array = _array;
        _array = [];
        _length = 0;
        ArrayPool<T>.Shared.Return(array, RuntimeHelpers.IsReferenceOrContainsReferences<T>());
        returned();
    }

    private void Ensure(int sizeHint)
    {
        ThrowIfDisposed();
        ArgumentOutOfRangeException.ThrowIfNegative(sizeHint);
        var needed = checked(_length + Math.Max(sizeHint, 1));
        if (needed <= _array.Length)
        {
            return;
        }

        var next = ArrayPool<T>.Shared.Rent(Math.Max(needed, checked(_array.Length * 2)));
        _array.AsSpan(0, _length).CopyTo(next);
        ArrayPool<T>.Shared.Return(_array, RuntimeHelpers.IsReferenceOrContainsReferences<T>());
        _array = next;
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed != 0, this);
}
