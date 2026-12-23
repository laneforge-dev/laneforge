using System.Text;
using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Sessions;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexApprovalsTests
{
    [Fact]
    public void Command_approval_opens_a_pending_input()
    {
        var state = new CodexSessionState("/repo");
        var id = new CodexRequestId("900");

        var request = CodexApprovals.TryOpen(id, CodexMethod.CommandExecutionRequestApproval,
            Encoding.UTF8.GetBytes("""{"itemId":"cmd-1","command":"rm -rf build","cwd":"/repo","reason":"clean"}"""), state);

        request.Should().NotBeNull();
        request!.RequestId.Should().Be("900");
        request.Action.Should().Be(PendingInputAction.RunCommand);
        request.Detail.Should().Be("rm -rf build");
        request.Reason.Should().Be("clean");
        request.WorkingDirectory.Should().Be("/repo");
        request.ToolName.Should().Be("Bash");
        request.ToolUseId.Should().Be("cmd-1");
        request.CanAllowForSession.Should().BeTrue();
        state.Approvals.Count.Should().Be(1);
    }

    [Theory]
    [InlineData(PendingInputDecision.Allow, "accept")]
    [InlineData(PendingInputDecision.AllowForSession, "acceptForSession")]
    [InlineData(PendingInputDecision.Deny, "decline")]
    public void Answer_maps_to_codex_decision(PendingInputDecision decision, string expected)
    {
        var reply = CodexApprovals.Decision(
            new CodexPendingApproval(new CodexRequestId("1"), CodexApprovalKind.Command),
            new PendingInputAnswer(decision, null, null, new Dictionary<string, string>()));

        reply.Should().Be(new CodexReplyDecision(expected));
    }

    [Fact]
    public void Unsupported_approvals_are_declined()
    {
        CodexApprovals.IsUnsupported(CodexMethod.PermissionsRequestApproval).Should().BeTrue();
        CodexApprovals.UnsupportedDecision(CodexMethod.PermissionsRequestApproval).Should().Be(new CodexReplyDecision("decline"));
        CodexApprovals.UnsupportedDecision(CodexMethod.ApplyPatchApproval).Should().Be(new CodexReplyDecision("denied"));
    }

    [Fact]
    public void Taking_an_answered_request_twice_throws()
    {
        var state = new CodexSessionState("/repo");
        CodexApprovals.TryOpen(new CodexRequestId("1"), CodexMethod.FileChangeRequestApproval, "{}"u8, state);
        state.Approvals.Take("1");

        var act = () => state.Approvals.Take("1");

        act.Should().Throw<InputAlreadyClosedException>();
    }
}
