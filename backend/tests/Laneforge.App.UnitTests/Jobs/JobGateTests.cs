using Laneforge.App.Jobs;

namespace Laneforge.App.UnitTests.Jobs;

public sealed class JobGateTests
{
    [Fact]
    public async Task Pause_waits_for_running_jobs_and_holds_new_runs_until_resumed()
    {
        var gate = new JobGate();
        var cancellationToken = TestContext.Current.CancellationToken;
        var running = await gate.EnterAsync(cancellationToken);

        var pause = gate.PauseAsync(cancellationToken);
        pause.IsCompleted.Should().BeFalse();
        running.Dispose();
        var paused = await pause.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);

        var next = gate.EnterAsync(cancellationToken);
        await Task.Delay(50, cancellationToken);
        next.IsCompleted.Should().BeFalse();
        paused.Dispose();
        (await next.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken)).Dispose();
    }
}
