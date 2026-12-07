using System.Threading.Channels;
using Laneforge.Core.Agents.UsageLimits;
using Laneforge.Host.Features.UsageLimits.Models;

namespace Laneforge.Host.Features.UsageLimits.Services;

[SingletonService]
internal sealed class UsageLimitUpdates
{
    private readonly Channel<UsageLimitUpdate> _updates = Channel.CreateBounded<UsageLimitUpdate>(
        new BoundedChannelOptions(64)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

    public void Publish(AgentVendor provider, UsageLimitReading update) =>
        _updates.Writer.TryWrite(new UsageLimitUpdate(provider, update));

    public IAsyncEnumerable<UsageLimitUpdate> ReadAllAsync(CancellationToken cancellationToken) =>
        _updates.Reader.ReadAllAsync(cancellationToken);
}
