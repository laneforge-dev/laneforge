using Laneforge.Agents.Models.Events;
using Laneforge.App.Costs.Insights;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.App.Sessions.Persistence;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Costs;

public sealed class CostActivityReaderTests : IAsyncLifetime
{
    private readonly AppHarness _harness = AppHarness.Create().Build();
    private Guid _sessionId;

    public async ValueTask InitializeAsync()
    {
        await _harness.InitializeAsync();
        var repository = Seed.Repository();
        var lane = Seed.Lane(repository.Id);
        var session = Seed.Session(repository.Id, lane.Id);
        _sessionId = session.Id;
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(lane);
            work.Store.AgentSessions.Add(session);
        });
        await AppendAsync(1,
            new PromptSent("hi", []),
            new ToolStarted(new AgentToolCall("t1", "Read", AgentToolCategory.Read, "{\"file\":\"a\"}", "/repo/a.cs")),
            new ToolFinished("t1", "abcd", true, null, []),
            new FileChanged("/repo/b.cs", "t2"),
            new RetryScheduled(Detail: "again"),
            new TextReceived("ignored", []));
    }

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    [Fact]
    public async Task Json_paths_match_the_stored_event_payloads()
    {
        var activity = await ReadAsync(6);

        activity.Activity.Select(item => item.Kind).Should().Equal(
            CostActivityKind.Prompt, CostActivityKind.ToolStarted, CostActivityKind.ToolFinished, CostActivityKind.FileChanged, CostActivityKind.Retry);
        var started = activity.Activity[1];
        started.Sequence.Should().Be(2);
        started.ToolUseId.Should().Be("t1");
        started.ToolName.Should().Be("Read");
        started.ToolCategory.Should().Be(AgentToolCategory.Read);
        started.ToolInput.Should().Be("{\"file\":\"a\"}");
        started.FilePath.Should().Be("/repo/a.cs");
        var finished = activity.Activity[2];
        finished.ToolUseId.Should().Be("t1");
        finished.ResultLength.Should().Be(4);
        finished.IsError.Should().BeTrue();
        finished.ToolInput.Should().BeNull();
        activity.Activity[3].FilePath.Should().Be("/repo/b.cs");
        activity.Activity[3].ToolUseId.Should().Be("t2");
    }

    [Fact]
    public async Task Same_last_sequence_hits_the_cache_and_a_new_event_misses()
    {
        var first = await ReadAsync(6);
        await AppendAsync(7, new FileChanged("/repo/c.cs", null));

        (await ReadAsync(6)).Should().BeSameAs(first);
        (await ReadAsync(7)).Activity.Should().HaveCount(6);
    }

    private async Task<SessionCostActivity> ReadAsync(long lastSequence)
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<CostActivityReader>().ReadAsync(new SessionActivityKey(_sessionId, lastSequence), TestContext.Current.CancellationToken);
    }

    private Task AppendAsync(long firstSequence, params AgentEvent[] events) =>
        _harness.CommitAsync(work =>
        {
            for (var index = 0; index < events.Length; index++)
            {
                work.Store.AgentEvents.Append(_sessionId, firstSequence + index, events[index], Seed.Now);
            }
        });
}
