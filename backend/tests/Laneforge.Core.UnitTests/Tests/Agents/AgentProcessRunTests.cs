using System.Diagnostics;
using Laneforge.Core.Agents.Common;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class AgentProcessRunTests
{
    [Fact]
    public async Task EmitAsync_Should_ApplyBackpressure_When_EventBufferIsFull()
    {
        var run = new TestAgentProcessRun();
        for (var index = 0; index < AgentProcessRun.EventCapacity; index++)
        {
            await run.EmitTestEventAsync(index);
        }

        var blockedWrite = run.EmitTestEventAsync(AgentProcessRun.EventCapacity).AsTask();
        blockedWrite.IsCompleted.Should().BeFalse();

        run.Events.TryRead(out var first).Should().BeTrue();
        first!.Text.Should().Be("0");
        await blockedWrite.WaitAsync(TestContext.Current.CancellationToken);

        List<string?> remaining = [];
        while (run.Events.TryRead(out var agentEvent))
        {
            remaining.Add(agentEvent.Text);
        }

        remaining.Should().HaveCount(AgentProcessRun.EventCapacity);
        remaining[^1].Should().Be(AgentProcessRun.EventCapacity.ToString());
    }

    [Fact]
    public async Task DisposeAsync_Should_UnblockPump_When_EventBufferIsFull()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var startInfo = new ProcessStartInfo("/bin/sh")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add("-c");
        startInfo.ArgumentList.Add("while true; do echo event; done");
        var process = Process.Start(startInfo)!;
        var run = new BlockingAgentProcessRun(process);
        await Task.Delay(100, TestContext.Current.CancellationToken);

        await run.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
    }

    private sealed class TestAgentProcessRun() : AgentProcessRun(new Process(), TimeSpan.Zero)
    {
        public override string? ExternalSessionId => null;

        protected override string ExitedWithCodePrefix => string.Empty;

        protected override string NotRunningMessage => string.Empty;

        public ValueTask EmitTestEventAsync(int index) =>
            EmitAsync(new AgentEvent(AgentEventKind.Text, Text: index.ToString()));

        public override Task SendAsync(AgentPrompt prompt, CancellationToken cancellationToken) => Task.CompletedTask;

        public override Task InterruptAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        protected override Task HandleLineAsync(string line) => Task.CompletedTask;

        protected override Task InterruptOnStopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class BlockingAgentProcessRun : AgentProcessRun
    {
        public BlockingAgentProcessRun(Process process)
            : base(process, TimeSpan.Zero) => StartPump();

        public override string? ExternalSessionId => null;

        protected override string ExitedWithCodePrefix => string.Empty;

        protected override string NotRunningMessage => string.Empty;

        public override Task SendAsync(AgentPrompt prompt, CancellationToken cancellationToken) => Task.CompletedTask;

        public override Task InterruptAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        protected override async Task HandleLineAsync(string line) =>
            await EmitAsync(new AgentEvent(AgentEventKind.Text, Text: line));

        protected override Task InterruptOnStopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
