using Laneforge.Agents.Codex.AppServer;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexRpcExceptionTests
{
    [Fact]
    public void Active_writer_text_is_recognized() =>
        new CodexRpcException(-32000, "thread x already has an active writer", new AgentFailure(AgentFailureReason.Rejected, "thread x already has an active writer")).IsActiveWriter.Should().BeTrue();

    [Fact]
    public void No_active_turn_code_is_recognized() =>
        new CodexRpcException(-32600, "no active turn to interrupt", new AgentFailure(AgentFailureReason.Rejected, "no active turn to interrupt")).IsNoActiveTurn.Should().BeTrue();

    [Fact]
    public void Other_errors_are_not_active_writer() =>
        new CodexRpcException(-32000, "turn rejected", new AgentFailure(AgentFailureReason.Rejected, "turn rejected")).IsActiveWriter.Should().BeFalse();
}
