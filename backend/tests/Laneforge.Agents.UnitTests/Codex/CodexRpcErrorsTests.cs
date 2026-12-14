using Laneforge.Agents.Codex.AppServer;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexRpcErrorsTests
{
    [Fact]
    public void Active_writer_text_is_recognized() =>
        CodexRpcErrors.IsActiveWriter(new CodexRpcException(-32000, "thread x already has an active writer")).Should().BeTrue();

    [Fact]
    public void No_active_turn_code_is_recognized() =>
        CodexRpcErrors.IsNoActiveTurn(new CodexRpcException(-32600, "no active turn to interrupt")).Should().BeTrue();

    [Fact]
    public void Other_errors_are_not_active_writer() =>
        CodexRpcErrors.IsActiveWriter(new CodexRpcException(-32000, "turn rejected")).Should().BeFalse();
}
