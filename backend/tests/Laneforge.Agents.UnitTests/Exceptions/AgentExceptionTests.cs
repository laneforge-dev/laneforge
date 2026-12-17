using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Installation;
using Laneforge.Agents.Models.Launcher;
using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Agents.Models.Sessions;
using Laneforge.Agents.Models.UsageLimits;
using Laneforge.Common.Errors;
using Laneforge.Testing.Texts;

namespace Laneforge.Agents.UnitTests.Exceptions;

public sealed class AgentExceptionTests
{
    private static readonly AgentId Agent = new("claude-code");

    public static TheoryData<LaneforgeException, LaneforgeErrorKind, string> Exceptions() => new()
    {
        { new AgentNotFoundException(Agent), LaneforgeErrorKind.NotFound, "Agent.Unknown" },
        { new AgentUnavailableException(new AgentReadiness(Agent, AgentReadinessState.NotReady, AgentReadinessStep.Executable, TestText.Of("Missing."), null, null, null, [], DateTimeOffset.UnixEpoch)), LaneforgeErrorKind.Unavailable, "Agent.Unavailable" },
        { new AgentLiveUnavailableException(Agent, "Busy.", new AgentFailure(AgentFailureReason.Rejected)), LaneforgeErrorKind.Unavailable, "Agent.LiveUnavailable" },
        { new AgentStartFailedException(Agent, "Failed.", new AgentFailure(AgentFailureReason.Rejected)), LaneforgeErrorKind.Failed, "Agent.StartFailed" },
        { new AgentSendFailedException(Agent, "Failed.", new AgentFailure(AgentFailureReason.Rejected)), LaneforgeErrorKind.Failed, "Agent.SendFailed" },
        { new AgentProtocolException(Agent, "Failed.", new AgentFailure(AgentFailureReason.Rejected)), LaneforgeErrorKind.Failed, "Agent.ProtocolError" },
        { new InputAlreadyClosedException("request-1"), LaneforgeErrorKind.Conflict, "PendingInput.Resolved" },
        { new AttachmentRejectedException("a.png", AttachmentRejection.TooLarge, "too large", 1), LaneforgeErrorKind.Invalid, "Attachment.Rejected" },
        { new AgentTranscriptDeleteException(Agent, "session-1", TranscriptDeleteProblem.SessionOpen, "active writer"), LaneforgeErrorKind.Conflict, "LaneDeletion.TranscriptNotDeleted" },
        { new AgentHookPayloadException(Agent, AgentHookKind.Stop, HookPayloadProblem.NotAnObject), LaneforgeErrorKind.Invalid, "Hook.InvalidPayload" },
        { new AgentHookUnsupportedException(Agent, AgentHookKind.Wait), LaneforgeErrorKind.NotFound, "Hook.Unsupported" },
        { new AgentHookInstallException(Agent, "Failed.", new AgentFailure(AgentFailureReason.Rejected)), LaneforgeErrorKind.Failed, "Plugin.InstallFailed" }
    };

    [Theory]
    [MemberData(nameof(Exceptions))]
    public void Exception_has_kind_and_code(LaneforgeException exception, LaneforgeErrorKind kind, string code)
    {
        exception.Kind.Should().Be(kind);
        exception.ErrorCode.Should().Be(code);
        exception.Title.Should().NotBeNullOrWhiteSpace();
        exception.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Every_agent_exception_is_covered()
    {
        var covered = Exceptions().Select(row => ((ITheoryDataRow)row).GetData()[0]!.GetType());
        var declared = typeof(AgentsErrorCodes).Assembly.GetTypes().Where(type => type is { IsPublic: true, IsAbstract: false } && type.IsSubclassOf(typeof(LaneforgeException)));

        covered.Should().BeEquivalentTo(declared);
    }
}
