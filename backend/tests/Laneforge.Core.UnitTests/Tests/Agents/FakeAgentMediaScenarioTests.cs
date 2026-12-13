using Laneforge.Core.Abstraction.Agents;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class FakeAgentMediaScenarioTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("MEDIA_IMAGE", "Tool")]
    [InlineData("MEDIA_WRITE", "Written")]
    [InlineData("MEDIA_MENTION", "Mentioned")]
    public async Task FakeClaude_Should_EmitMedia_When_ScenarioPromptIsSent(string prompt, string source)
    {
        var request = new AgentStartRequest(CreateWorkingDirectory(), AgentModes.AcceptEdits, null);
        var adapter = new ClaudeCodeAdapter(
            TestPlatform.Locator(),
            TestPlatform.Launcher,
            Options.Create(new ClaudeCodeOptions { ExecutablePath = FakeAgentExecutables.Claude, StopTimeout = TimeSpan.FromSeconds(5) }));
        await using var run = await adapter.StartAsync(request, Token);

        await run.SendAsync(prompt, Token);
        var events = await AgentRunReader.ReadUntilAsync(run, agentEvent => agentEvent.Status == AgentSessionStatus.Idle, Timeout, Token);

        events.SelectMany(agentEvent => agentEvent.MediaCaptures ?? []).Select(capture => capture.Source.ToString()).Should().Contain(source);
    }

    [Theory]
    [InlineData("MEDIA_IMAGE", "Tool")]
    [InlineData("MEDIA_GENERATE", "Generated")]
    [InlineData("MEDIA_WRITE", "Written")]
    [InlineData("MEDIA_MENTION", "Mentioned")]
    public async Task FakeCodex_Should_EmitMedia_When_ScenarioPromptIsSent(string prompt, string source)
    {
        var request = new AgentStartRequest(CreateWorkingDirectory(), AgentModes.AcceptEdits, null);
        await using var run = await StartCodexAsync(request);

        await run.SendAsync(prompt, Token);
        var events = await AgentRunReader.ReadUntilAsync(run, agentEvent => agentEvent.Status == AgentSessionStatus.Idle, Timeout, Token);

        events.SelectMany(agentEvent => agentEvent.MediaCaptures ?? []).Select(capture => capture.Source.ToString()).Should().Contain(source);
    }

    [Fact]
    public async Task FakeCodex_Should_ReportUsageLimit_When_ImageGenerationFails()
    {
        var request = new AgentStartRequest(CreateWorkingDirectory(), AgentModes.AcceptEdits, null);
        await using var run = await StartCodexAsync(request);

        await run.SendAsync("MEDIA_GENERATE_FAIL", Token);
        var events = await AgentRunReader.ReadUntilAsync(run, agentEvent => agentEvent.Status == AgentSessionStatus.Idle, Timeout, Token);

        events.Single(agentEvent => agentEvent is { Kind: AgentEventKind.ToolResult, ToolUseId: not null } && agentEvent.ToolUseId.StartsWith("ig-", StringComparison.Ordinal))
            .ToolResultData.Should().Contain("usageLimitExceeded");
    }

    private static async Task<IAgentRun> StartCodexAsync(AgentStartRequest request)
    {
        var adapter = new CodexAdapter(
            TestPlatform.Locator(),
            TestPlatform.Launcher,
            Options.Create(new CodexOptions
            {
                ExecutablePath = FakeAgentExecutables.Codex,
                StopTimeout = TimeSpan.FromSeconds(5),
                RequestTimeout = TimeSpan.FromSeconds(30)
            }),
            TimeProvider.System);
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
