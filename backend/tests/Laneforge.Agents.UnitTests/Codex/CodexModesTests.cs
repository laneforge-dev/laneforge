using Laneforge.Agents.Codex;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexModesTests
{
    [Theory]
    [InlineData(AgentModes.Plan, "read-only", "never")]
    [InlineData(AgentModes.Default, "workspace-write", "on-request")]
    [InlineData(AgentModes.AcceptEdits, "workspace-write", "on-request")]
    public void Modes_map_to_sandbox(string mode, string sandbox, string approvalPolicy) =>
        CodexModes.ToSandbox(mode).Should().Be(new CodexSandbox(sandbox, approvalPolicy));

    [Fact]
    public void Unknown_mode_throws() =>
        ((Action)(() => CodexModes.ToSandbox("yolo"))).Should().Throw<ArgumentOutOfRangeException>();
}
