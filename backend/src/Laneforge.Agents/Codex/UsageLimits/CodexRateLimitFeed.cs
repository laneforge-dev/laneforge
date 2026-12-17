using System.Threading.Channels;

namespace Laneforge.Agents.Codex.UsageLimits;

[SingletonService]
internal sealed class CodexRateLimitFeed
{
    private readonly Channel<UsageLimitReading> _channel = Channel.CreateBounded<UsageLimitReading>(
        new BoundedChannelOptions(16) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true, SingleWriter = false });

    public void Publish(UsageLimitReading reading) => _channel.Writer.TryWrite(reading);

    public IAsyncEnumerable<UsageLimitReading> ReadAllAsync(CancellationToken cancellationToken) => _channel.Reader.ReadAllAsync(cancellationToken);
}
