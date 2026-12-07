using Laneforge.Host.Features.Agents.Services;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class SessionLockPoolTests
{
    [Fact]
    public async Task RunAsync_Should_SerializeWorkForSameSession()
    {
        var pool = new AgentSessionWriteLocks();
        var sessionId = Guid.NewGuid();
        var active = 0;
        var maximumActive = 0;

        var tasks = Enumerable.Range(0, 8).Select(_ => pool.RunAsync(sessionId, async () =>
        {
            var current = Interlocked.Increment(ref active);
            maximumActive = Math.Max(maximumActive, current);
            await Task.Yield();
            Interlocked.Decrement(ref active);
        }, TestContext.Current.CancellationToken));

        await Task.WhenAll(tasks);

        maximumActive.Should().Be(1);
    }

    [Fact]
    public async Task RunAsync_Should_AllowDifferentSessionsConcurrently()
    {
        var pool = new AgentSessionWriteLocks();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = pool.RunAsync(Guid.NewGuid(), async () =>
        {
            started.SetResult();
            await release.Task;
        }, TestContext.Current.CancellationToken);
        await started.Task;

        var secondCompleted = false;
        await pool.RunAsync(Guid.NewGuid(), () =>
        {
            secondCompleted = true;
            return Task.CompletedTask;
        }, TestContext.Current.CancellationToken);
        release.SetResult();
        await first;

        secondCompleted.Should().BeTrue();
    }
}
