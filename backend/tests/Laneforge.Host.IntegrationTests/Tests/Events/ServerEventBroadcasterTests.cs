using Laneforge.Host.Features.Events.Services;

namespace Laneforge.Host.IntegrationTests.Tests.Events;

public sealed class ServerEventBroadcasterTests
{
    [Fact]
    public void Publish_Should_DisconnectSubscriber_When_ItsBufferIsFull()
    {
        var broadcaster = new ServerEventBroadcaster();
        using var subscription = broadcaster.Subscribe();

        for (var index = 0; index < 257; index++)
        {
            broadcaster.Publish("test", index.ToString());
        }

        broadcaster.SubscriberCount.Should().Be(0);
    }
}
