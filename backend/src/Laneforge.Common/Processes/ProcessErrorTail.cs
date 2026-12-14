using System.Text;

namespace Laneforge.Common.Processes;

internal sealed class ProcessErrorTail(int capacity)
{
    private readonly object _gate = new();
    private readonly byte[] _buffer = new byte[capacity];
    private int _length;
    private int _start;

    public void Append(ReadOnlySpan<byte> bytes)
    {
        lock (_gate)
        {
            foreach (var value in bytes)
            {
                if (_length < _buffer.Length)
                {
                    _buffer[(_start + _length) % _buffer.Length] = value;
                    _length++;
                }
                else
                {
                    _buffer[_start] = value;
                    _start = (_start + 1) % _buffer.Length;
                }
            }
        }
    }

    public override string ToString()
    {
        lock (_gate)
        {
            var bytes = new byte[_length];
            for (var index = 0; index < _length; index++)
            {
                bytes[index] = _buffer[(_start + index) % _buffer.Length];
            }

            return Encoding.UTF8.GetString(bytes);
        }
    }
}
