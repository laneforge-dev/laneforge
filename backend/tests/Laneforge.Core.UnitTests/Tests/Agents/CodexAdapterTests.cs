using System.Text.Json;
using Laneforge.Core.Abstraction.Agents;
using Laneforge.Core.Agents.Common;
using Laneforge.Core.Agents.Exceptions;
using Laneforge.Core.PendingInputs.Models;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class CodexAdapterTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(AgentModes.AcceptEdits, "workspace-write", "on-request")]
    [InlineData(AgentModes.Plan, "read-only", "never")]
    [InlineData(AgentModes.Default, "workspace-write", "on-request")]
    public void Map_Should_ReturnSandboxAndApprovalPolicy_When_ModeIsKnown(string mode, string sandbox, string approvalPolicy)
    {
        CodexModes.Map(mode).Should().Be((sandbox, approvalPolicy));
    }

    [Fact]
    public void Request_Should_WriteJsonRpcLineWithoutVersion_When_ParamsAreGiven()
    {
        var line = CodexMessages.TurnStart(7, "t1", "Fix \"it\"\nnow");

        using var document = JsonDocument.Parse(line);
        line.Should().NotContain("\n").And.NotContain("jsonrpc");
        document.RootElement.GetProperty("id").GetInt64().Should().Be(7);
        document.RootElement.GetProperty("params").GetProperty("input")[0].GetProperty("text").GetString().Should().Be("Fix \"it\"\nnow");
    }

    [Fact]
    public async Task StartAsync_Should_StartThreadAndStreamTurn_When_PromptIsSent()
    {
        var workingDirectory = CreateWorkingDirectory();
        await using var run = await StartInitializedAsync(CreateAdapter(FakeAgentExecutables.Codex),
            new AgentStartRequest(workingDirectory, AgentModes.AcceptEdits, null));

        await run.SendAsync("WRITE:hello.txt", Token);
        var events = await AgentRunReader.ReadUntilAsync(run, agentEvent => agentEvent.Status == AgentSessionStatus.Idle, Timeout, Token);

        run.ExternalSessionId.Should().StartWith("fake-thread-");
        events.Select(agentEvent => agentEvent.Kind).Should().Equal(
            AgentEventKind.Status,
            AgentEventKind.ToolUse,
            AgentEventKind.FileChange,
            AgentEventKind.Text,
            AgentEventKind.Usage,
            AgentEventKind.Status);
        events.Single(agentEvent => agentEvent.Kind == AgentEventKind.FileChange).FilePath.Should().EndWith($"{Path.DirectorySeparatorChar}hello.txt");
        events.Single(agentEvent => agentEvent.Kind == AgentEventKind.Usage).Should().Match<AgentEvent>(usage =>
            usage.InputTokens == 100 && usage.OutputTokens == 20 && usage.CostUsd == null);
        File.Exists(Path.Combine(workingDirectory, "hello.txt")).Should().BeTrue();
    }

    [Fact]
    public async Task StartAsync_Should_ResumeGivenThread_When_ResumeSessionIdIsSet()
    {
        await using var run = await StartInitializedAsync(CreateAdapter(FakeAgentExecutables.Codex),
            new AgentStartRequest(CreateWorkingDirectory(), AgentModes.AcceptEdits, "thread-to-resume"));

        run.ExternalSessionId.Should().Be("thread-to-resume");
    }

    [Fact]
    public async Task StartAsync_Should_ForkGivenThread_When_ResumeHasAnActiveWriter()
    {
        await using var run = await StartInitializedAsync(CreateAdapter(FakeAgentExecutables.Codex),
            new AgentStartRequest(CreateWorkingDirectory(), AgentModes.AcceptEdits, "active-writer-thread"));

        run.ExternalSessionId.Should().Be("forked-active-writer-thread");
    }

    [Fact]
    public void CleanTerminalText_Should_RemoveAnsiFormatting()
    {
        AgentProcessRun.CleanTerminalText("\u001b[2mtext\u001b[0m \u001b[31mERROR\u001b[0m").Should().Be("text ERROR");
    }

    [Fact]
    public async Task RespondAsync_Should_SendApprovalDecision_When_CodexAsksForCommandApproval()
    {
        await using var run = await StartInitializedAsync(CreateAdapter(FakeAgentExecutables.Codex),
            new AgentStartRequest(CreateWorkingDirectory(), AgentModes.Default, null));

        await run.SendAsync("APPROVE please", Token);
        var requested = await AgentRunReader.ReadUntilAsync(
            run,
            agentEvent => agentEvent.Kind == AgentEventKind.InputRequested,
            Timeout,
            Token);
        var approval = requested.Single(agentEvent => agentEvent.Kind == AgentEventKind.InputRequested).InputRequest!;
        await run.RespondAsync(approval.RequestId, new PendingInputAnswer(PendingInputDecision.AllowForSession), Token);
        var events = await AgentRunReader.ReadUntilAsync(run, agentEvent => agentEvent.Status == AgentSessionStatus.Idle, Timeout, Token);

        approval.Title.Should().Be("Run a command");
        approval.Detail.Should().Be("rm -rf build");
        approval.Reason.Should().Contain("Folder:");
        approval.CanAllowForSession.Should().BeTrue();
        events.Should().Contain(agentEvent =>
            agentEvent.Kind == AgentEventKind.ToolResult && agentEvent.Text == "acceptForSession" && !agentEvent.IsError);
    }

    [Fact]
    public async Task StopAsync_Should_InterruptTurnAndEmitStopped_When_TurnIsRunning()
    {
        await using var run = await StartInitializedAsync(CreateAdapter(FakeAgentExecutables.Codex),
            new AgentStartRequest(CreateWorkingDirectory(), AgentModes.AcceptEdits, null));
        await run.SendAsync("HANG forever", Token);
        await AgentRunReader.ReadUntilAsync(run, agentEvent => agentEvent.Status == AgentSessionStatus.Running, Timeout, Token);

        await run.StopAsync(Token);
        var events = await AgentRunReader.ReadUntilAsync(run, _ => false, Timeout, Token);

        events.Should().ContainSingle().Which.Status.Should().Be(AgentSessionStatus.Stopped);
        run.HasExited.Should().BeTrue();
    }

    [Fact]
    public async Task SendAsync_Should_EmitErrorAndFailed_When_ProcessCrashes()
    {
        await using var run = await StartInitializedAsync(CreateAdapter(FakeAgentExecutables.Codex),
            new AgentStartRequest(CreateWorkingDirectory(), AgentModes.AcceptEdits, null));

        await run.SendAsync("CRASH now", Token);
        var events = await AgentRunReader.ReadUntilAsync(run, agentEvent => agentEvent.Status == AgentSessionStatus.Failed, Timeout, Token);

        events.Should().Contain(agentEvent =>
            agentEvent.Kind == AgentEventKind.Error && agentEvent.Text!.Contains("exited with code 3") && agentEvent.Text.Contains("fake codex crashed"));
    }

    [Fact]
    public async Task StartAsync_Should_ThrowStartFailed_When_ProcessIsNotAnAppServer()
    {
        var timeProvider = new FakeTimeProvider();
        var adapter = CreateAdapter(FakeAgentExecutables.Claude, timeProvider);

        var act = () => timeProvider.AdvanceUntilCompletedAsync(
            StartInitializedAsync(adapter, new AgentStartRequest(CreateWorkingDirectory(), AgentModes.AcceptEdits, null)),
            RequestTimeout,
            Token);

        await act.Should().ThrowAsync<AgentStartFailedException>();
    }

    [Fact]
    public async Task StartAsync_Should_ThrowExecutableNotFound_When_PathDoesNotExist()
    {
        var adapter = CreateAdapter("/nonexistent/codex");

        var act = () => adapter.StartAsync(new AgentStartRequest(CreateWorkingDirectory(), AgentModes.AcceptEdits, null), Token);

        await act.Should().ThrowAsync<AgentExecutableNotFoundException>();
    }

    private static CodexAdapter CreateAdapter(string executablePath, TimeProvider? timeProvider = null) =>
        new(
            TestPlatform.Locator(),
            TestPlatform.Launcher,
            Options.Create(new CodexOptions
            {
                ExecutablePath = executablePath,
                StopTimeout = TimeSpan.FromSeconds(5),
                RequestTimeout = RequestTimeout
            }),
            timeProvider ?? TimeProvider.System);

    private static async Task<IAgentRun> StartInitializedAsync(CodexAdapter adapter, AgentStartRequest request)
    {
        var run = await adapter.StartAsync(request, Token);
        try
        {
            await ((IInitializableAgentRun)run).InitializeAsync(request, Token);
            return run;
        }
        catch
        {
            await run.DisposeAsync();
            throw;
        }
    }

    private static string CreateWorkingDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
