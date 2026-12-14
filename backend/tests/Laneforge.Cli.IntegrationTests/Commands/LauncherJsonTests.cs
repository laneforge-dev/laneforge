using System.Buffers;
using System.Text;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Launcher;
using Laneforge.Cli.Commands.Live;

namespace Laneforge.Cli.IntegrationTests.Commands;

public sealed class LauncherJsonTests
{
    [Fact]
    public void Report_is_written_with_text_phase()
    {
        var output = new ArrayBufferWriter<byte>();
        var launchId = Guid.Parse("11111111-2222-3333-4444-555555555555");

        LauncherJson.WriteReport(new AgentLaunchReport(new AgentId("claude-code"), "s1", launchId, 42, AgentLaunchPhase.Running), output);

        Encoding.UTF8.GetString(output.WrittenSpan).Should().Be(
            """{"agentId":"claude-code","externalSessionId":"s1","launchId":"11111111-2222-3333-4444-555555555555","pid":42,"phase":"running"}""");
    }

    [Theory]
    [InlineData("""{"other":1,"decision":"moved"}""", true, AgentLaunchDecision.Moved)]
    [InlineData("""{"decision":"unknown"}""", false, AgentLaunchDecision.Run)]
    [InlineData("\"Returned\"", true, AgentLaunchDecision.Returned)]
    [InlineData("\"busy\"", true, AgentLaunchDecision.Busy)]
    [InlineData("not json", false, AgentLaunchDecision.Run)]
    public void Decision_is_read(string json, bool expected, AgentLaunchDecision decision)
    {
        LauncherJson.TryReadDecision(Encoding.UTF8.GetBytes(json), out var read).Should().Be(expected);
        if (expected)
        {
            read.Should().Be(decision);
        }
    }

    [Fact]
    public void Launcher_route_is_the_live_route() =>
        AgentRoutes.Launcher(new AgentId("claude-code")).Should().Be("/api/live/claude-code/launcher");

    [Fact]
    public void Hook_route_uses_agent_and_kind_text() =>
        AgentRoutes.Hook(new AgentId("codex"), AgentHookKind.SessionStart).Should().Be("/api/hooks/codex/session-start");
}
