using Laneforge.Core.Agents.Common;
using Laneforge.Core.Agents.Exceptions;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class ClaudeCodeAdapterTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void BuildArguments_Should_AddResume_When_ResumeSessionIdIsSet()
    {
        var arguments = ClaudeCodeAdapter.BuildArguments(new AgentStartRequest("/tmp", AgentModes.Plan, "abc"), rtkAvailable: false);

        arguments.Should().Equal(
            "-p", "--input-format", "stream-json", "--output-format", "stream-json", "--verbose", "--permission-prompt-tool", "stdio",
            "--permission-mode", "plan", "--resume", "abc");
    }

    [Fact]
    public void BuildArguments_Should_AddAttachmentDirectory_When_Set()
    {
        var arguments = ClaudeCodeAdapter.BuildArguments(
            new AgentStartRequest("/tmp", AgentModes.Plan, null, AttachmentDirectory: "/data/attachments/s1"),
            rtkAvailable: false);

        arguments.Should().ContainInOrder("--add-dir", "/data/attachments/s1");
    }

    [Fact]
    public void BuildArguments_Should_AppendEnabledOptimizationInstructionsOnce()
    {
        var request = new AgentStartRequest(
            "/tmp",
            AgentModes.Plan,
            "abc",
            ConciseResponses: true,
            CompactCommandOutput: true);

        var arguments = ClaudeCodeAdapter.BuildArguments(request, rtkAvailable: true);

        arguments.Should().ContainInOrder(
            "--append-system-prompt",
            AgentOptimizations.BuildInstructions(true, true, rtkAvailable: true),
            "--resume",
            "abc");
        arguments.Count(argument => argument == "--append-system-prompt").Should().Be(1);
    }

    [Theory]
    [InlineData("CLAUDECODE", true)]
    [InlineData("CLAUDE_CODE_SESSION_ID", true)]
    [InlineData("_CLAUDE_CODE_ASSUME_FIRST_PARTY_BASE_URL", true)]
    [InlineData("ANTHROPIC_BASE_URL", false)]
    [InlineData("PATH", false)]
    public void IsInheritedClaudeVariable_Should_MatchOnlyClaudeVariables(string name, bool expected)
    {
        ClaudeCodeAdapter.IsInheritedClaudeVariable(name).Should().Be(expected);
    }

    [Fact]
    public async Task StartAsync_Should_StreamTurnEvents_When_PromptIsSent()
    {
        var workingDirectory = CreateWorkingDirectory();
        await using var run = await CreateAdapter(FakeAgentExecutables.Claude).StartAsync(
            new AgentStartRequest(workingDirectory, AgentModes.AcceptEdits, null),
            Token);

        await run.SendAsync("WRITE:hello.txt", Token);
        var events = await AgentRunReader.ReadUntilAsync(run, agentEvent => agentEvent.Status == AgentSessionStatus.Idle, Timeout, Token);

        events.Select(agentEvent => agentEvent.Kind).Should().Equal(
            AgentEventKind.Status,
            AgentEventKind.ToolUse,
            AgentEventKind.FileChange,
            AgentEventKind.ToolResult,
            AgentEventKind.Text,
            AgentEventKind.Usage,
            AgentEventKind.Status);
        events.Single(agentEvent => agentEvent.Kind == AgentEventKind.FileChange).FilePath
            .Should().EndWith($"{Path.DirectorySeparatorChar}hello.txt");
        File.Exists(Path.Combine(workingDirectory, "hello.txt")).Should().BeTrue();
        run.ExternalSessionId.Should().StartWith("fake-session-");
    }

    [Fact]
    public async Task StopAsync_Should_EmitStoppedAndCompleteEvents_When_RunIsIdle()
    {
        await using var run = await CreateAdapter(FakeAgentExecutables.Claude).StartAsync(
            new AgentStartRequest(CreateWorkingDirectory(), AgentModes.AcceptEdits, null),
            Token);

        await run.StopAsync(Token);
        List<AgentEvent> events = [];
        await foreach (var agentEvent in run.Events.ReadAllAsync(Token))
        {
            events.Add(agentEvent);
        }

        var stopped = events.Should().ContainSingle().Which;
        stopped.Status.Should().Be(AgentSessionStatus.Stopped);
        stopped.ExternalSessionId.Should().Be(run.ExternalSessionId);
        run.HasExited.Should().BeTrue();
    }

    [Fact]
    public async Task StartAsync_Should_EmitErrorAndFailed_When_ProcessCrashes()
    {
        await using var run = await CreateAdapter(FakeAgentExecutables.Claude).StartAsync(
            new AgentStartRequest(CreateWorkingDirectory(), AgentModes.AcceptEdits, "resume-me"),
            Token);

        await run.SendAsync("CRASH now", Token);
        var events = await AgentRunReader.ReadUntilAsync(run, agentEvent => agentEvent.Status == AgentSessionStatus.Failed, Timeout, Token);

        events.Should().Contain(agentEvent =>
            agentEvent.Kind == AgentEventKind.Error
            && agentEvent.Text!.Contains("exited with code 3")
            && agentEvent.Text.Contains("fake claude crashed"));
        events[^1].ExternalSessionId.Should().Be("resume-me");
    }

    [Fact]
    public async Task StartAsync_Should_Throw_When_ExecutableDoesNotExist()
    {
        var adapter = CreateAdapter("/nonexistent/claude");

        var act = () => adapter.StartAsync(new AgentStartRequest(CreateWorkingDirectory(), AgentModes.AcceptEdits, null), Token);

        await act.Should().ThrowAsync<AgentExecutableNotFoundException>();
    }

    private static ClaudeCodeAdapter CreateAdapter(string executablePath)
    {
        var options = Options.Create(new ClaudeCodeOptions { ExecutablePath = executablePath, StopTimeout = TimeSpan.FromSeconds(5) });
        return new ClaudeCodeAdapter(TestPlatform.Locator(),
            TestPlatform.Launcher, options);
    }

    private static string CreateWorkingDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
