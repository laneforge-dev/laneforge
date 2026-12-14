namespace Laneforge.App.Events;

internal sealed class ClientEventRing(int capacity)
{
    private readonly ClientEventFrame[] _frames = new ClientEventFrame[capacity];
    private readonly long[] _sequences = new long[capacity];
    private int _count;
    private int _next;

    public long FirstReplayable { get; private set; } = 1;

    public int Count => _count;

    public void Add(long sequence, in ClientEventFrame frame)
    {
        _frames[_next] = frame;
        _sequences[_next] = sequence;
        _next = (_next + 1) % _frames.Length;
        if (_count < _frames.Length)
        {
            _count++;
        }
    }

    public void Reset(long firstReplayable)
    {
        if (_count > 0)
        {
            Array.Clear(_frames);
        }

        _count = 0;
        _next = 0;
        FirstReplayable = firstReplayable;
    }

    public bool TryReplayAfter(long sequence, ClientEventSubscription subscription)
    {
        if (sequence + 1 < FirstReplayable)
        {
            return false;
        }

        if (_count == 0)
        {
            return true;
        }

        var oldest = (_next - _count + _frames.Length) % _frames.Length;
        if (_sequences[oldest] > sequence + 1)
        {
            return false;
        }

        for (var i = 0; i < _count; i++)
        {
            var index = (oldest + i) % _frames.Length;
            if (_sequences[index] > sequence)
            {
                subscription.Offer(_frames[index]);
            }
        }

        return true;
    }
}
