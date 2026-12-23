using Laneforge.Agents.Models.Identity;
using Laneforge.App.Live.Channels;
using Laneforge.Common.Runtime;
using Microsoft.Extensions.Time.Testing;

namespace Laneforge.App.UnitTests.Sessions;

public sealed class LiveChannelsTests
{
    private static readonly LiveChannelKey Key = new(new AgentId("fake"), "ext-1");

    private readonly LiveChannels _channels = new(RuntimeServices.Create(new FakeTimeProvider()));

    [Fact]
    public void Connect_reports_only_the_first_connection()
    {
        _channels.Connect(Key).Should().BeTrue();
        _channels.Connect(Key).Should().BeFalse();
        _channels.IsConnected(Key).Should().BeTrue();
    }

    [Fact]
    public async Task Notify_wakes_the_waiter()
    {
        var wait = _channels.WaitAsync(Key, TimeSpan.FromMinutes(1), CancellationToken.None);

        _channels.Notify(Key);

        (await wait).Outcome.Should().Be(PendingWaitOutcome.Resolved);
    }

    [Fact]
    public async Task Newer_wait_supersedes_the_older_one()
    {
        var older = _channels.WaitAsync(Key, TimeSpan.FromMinutes(1), CancellationToken.None);

        _ = _channels.WaitAsync(Key, TimeSpan.FromMinutes(1), CancellationToken.None);

        (await older).Outcome.Should().Be(PendingWaitOutcome.Superseded);
    }

    [Fact]
    public async Task Disconnect_cancels_the_waiter()
    {
        _channels.Connect(Key);
        var wait = _channels.WaitAsync(Key, TimeSpan.FromMinutes(1), CancellationToken.None);

        _channels.Disconnect(Key);

        (await wait).Outcome.Should().Be(PendingWaitOutcome.Cancelled);
        _channels.IsConnected(Key).Should().BeFalse();
    }
}
