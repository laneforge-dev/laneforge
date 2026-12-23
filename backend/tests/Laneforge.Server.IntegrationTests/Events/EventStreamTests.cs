using Laneforge.App.Abstraction.Events;
using Laneforge.Contracts.Events;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Async;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Server.IntegrationTests.Events;

public sealed class EventStreamTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly ServerHarness _server = new(AppHarness.Create().WithConfiguration("Laneforge:App:Events:SubscriberCapacity", "64"));

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    private IClientEventPublisher Publisher => _server.App.Services.GetRequiredService<IClientEventPublisher>();

    [Fact]
    public async Task Ready_comes_first_then_events_with_ids()
    {
        await using var reader = _server.OpenEvents();

        var ready = await reader.Should().ReceiveEventAsync(ClientEventTypes.Ready, TestTimeouts.Default);
        Publisher.Publish(new ReadyEvent(Start.AddSeconds(1), false));
        var published = await reader.ReadAsync(TestContext.Current.CancellationToken);

        ready.Id.Should().BeNull();
        ready.Data.Should().Contain("\"resumed\":false");
        published!.Id.Should().NotBeNullOrEmpty();
        published.Data.Should().Contain("2026-01-01T00:00:01");
    }

    [Fact]
    public async Task Reconnect_with_last_event_id_replays_the_gap()
    {
        string firstId;
        await using (var reader = _server.OpenEvents())
        {
            await reader.Should().ReceiveEventAsync(ClientEventTypes.Ready, TestTimeouts.Default);
            Publisher.Publish(new ReadyEvent(Start.AddSeconds(1), false));
            firstId = (await reader.ReadAsync(TestContext.Current.CancellationToken))!.Id!;
        }

        Publisher.Publish(new ReadyEvent(Start.AddSeconds(2), false));
        Publisher.Publish(new ReadyEvent(Start.AddSeconds(3), false));
        await using var resumed = _server.OpenEvents(firstId);

        var ready = await resumed.ReadAsync(TestContext.Current.CancellationToken);
        var second = await resumed.ReadAsync(TestContext.Current.CancellationToken);
        var third = await resumed.ReadAsync(TestContext.Current.CancellationToken);

        ready!.Data.Should().Contain("\"resumed\":true");
        second!.Data.Should().Contain("2026-01-01T00:00:02");
        third!.Data.Should().Contain("2026-01-01T00:00:03");
    }

    [Fact]
    public async Task Id_from_another_server_run_gets_resync()
    {
        string oldId;
        await using (var reader = _server.OpenEvents())
        {
            await reader.Should().ReceiveEventAsync(ClientEventTypes.Ready, TestTimeouts.Default);
            Publisher.Publish(new ReadyEvent(Start, false));
            oldId = (await reader.ReadAsync(TestContext.Current.CancellationToken))!.Id!;
        }

        await using var restarted = new ServerHarness();
        await restarted.InitializeAsync();
        await using var resumed = restarted.OpenEvents(oldId);

        await resumed.Should().ReceiveEventAsync(ClientEventTypes.Ready, TestTimeouts.Default);
        await resumed.Should().ReceiveEventAsync(ClientEventTypes.Resync, TestTimeouts.Default);
    }

    [Fact]
    public async Task Heartbeat_comment_is_sent_after_the_interval()
    {
        await using var reader = _server.OpenEvents();
        await reader.Should().ReceiveEventAsync(ClientEventTypes.Ready, TestTimeouts.Default);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var pending = reader.ReadAsync(stop.Token);

        await Eventually.UntilAsync(() =>
        {
            _server.App.Time.Advance(TimeSpan.FromSeconds(16));
            return reader.Comments > 0;
        }, cancellationToken: TestContext.Current.CancellationToken);

        await stop.CancelAsync();
        await FluentActions.Awaiting(() => pending).Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task One_comment_follows_an_event_long_before_the_heartbeat()
    {
        await using var reader = _server.OpenEvents();
        await reader.Should().ReceiveEventAsync(ClientEventTypes.Ready, TestTimeouts.Default);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        var afterReady = reader.ReadAsync(stop.Token);
        await AdvanceUntilCommentsAsync(reader, 1);
        Publisher.Publish(new ReadyEvent(Start.AddSeconds(1), false));
        (await afterReady)!.Data.Should().Contain("2026-01-01T00:00:01");

        var afterEvent = reader.ReadAsync(stop.Token);
        await AdvanceUntilCommentsAsync(reader, 2);
        for (var i = 0; i < 20; i++)
        {
            _server.App.Time.Advance(TimeSpan.FromMilliseconds(100));
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }

        reader.Comments.Should().Be(2);
        await stop.CancelAsync();
        await FluentActions.Awaiting(() => afterEvent).Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task Burst_beyond_capacity_sends_resync_and_keeps_the_stream_open()
    {
        await using var reader = _server.OpenEvents();
        await reader.Should().ReceiveEventAsync(ClientEventTypes.Ready, TestTimeouts.Default);

        for (var i = 0; i < 3000; i++)
        {
            Publisher.Publish(new ReadyEvent(Start, false));
        }

        await reader.Should().ReceiveEventAsync(ClientEventTypes.Resync, TestTimeouts.Default);

        (await ReceiveMarkerAsync(reader, Start.AddDays(1))).Should().BeTrue();
    }

    private async Task AdvanceUntilCommentsAsync(SseReader reader, int comments)
    {
        for (var i = 0; i < 40 && reader.Comments < comments; i++)
        {
            _server.App.Time.Advance(TimeSpan.FromMilliseconds(100));
            await Task.Delay(25, TestContext.Current.CancellationToken);
        }

        reader.Comments.Should().Be(comments);
    }

    private async Task<bool> ReceiveMarkerAsync(SseReader reader, DateTimeOffset marker)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TestTimeouts.Default);
        var text = marker.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        Publisher.Publish(new ReadyEvent(marker, false));
        while (await reader.ReadAsync(timeout.Token) is { } message)
        {
            if (message.Data.Contains(text, StringComparison.Ordinal))
            {
                return true;
            }

            if (message.Event == ClientEventTypes.Resync)
            {
                Publisher.Publish(new ReadyEvent(marker, false));
            }
        }

        return false;
    }
}
