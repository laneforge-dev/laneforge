using System.Text.Json;
using Laneforge.Core.Abstraction.Agents;
using Laneforge.Core.Agents.Common;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class CodexMessagesTests
{
    [Fact]
    public void Initialize_Should_WriteClientInfo_When_Created()
    {
        CodexMessages.Initialize(1).Should().Be(
            """{"id":1,"method":"initialize","params":{"clientInfo":{"name":"laneforge","title":"Laneforge","version":"0.1.0"}}}""");
    }

    [Fact]
    public void Initialized_Should_WriteMethodOnly_When_Created()
    {
        CodexMessages.Initialized().Should().Be("""{"method":"initialized"}""");
    }

    [Fact]
    public void ThreadStart_Should_OmitThreadId_When_NewThreadStarts()
    {
        CodexMessages.ThreadStart(2, "/w", AgentModes.AcceptEdits).Should().Be(
            """{"id":2,"method":"thread/start","params":{"cwd":"/w","sandbox":"workspace-write","approvalPolicy":"on-request"}}""");
    }

    [Fact]
    public void ThreadResume_Should_WriteThreadIdFirst_When_ThreadResumes()
    {
        CodexMessages.ThreadResume(2, "/w", AgentModes.Default, "t1").Should().Be(
            """{"id":2,"method":"thread/resume","params":{"threadId":"t1","cwd":"/w","sandbox":"workspace-write","approvalPolicy":"on-request"}}""");
    }

    [Fact]
    public void ThreadFork_Should_WriteThreadIdAndOverrides_When_ThreadForks()
    {
        CodexMessages.ThreadFork(2, "/w", AgentModes.Default, "t1").Should().Be(
            """{"id":2,"method":"thread/fork","params":{"threadId":"t1","cwd":"/w","sandbox":"workspace-write","approvalPolicy":"on-request"}}""");
    }

    [Fact]
    public void ThreadStartAndResume_Should_WriteEnabledOptimizationInstructions()
    {
        var expected = AgentOptimizations.BuildInstructions(true, true, rtkAvailable: true);
        using var start = JsonDocument.Parse(CodexMessages.ThreadStart(
            2,
            "/w",
            AgentModes.Default,
            instructions: expected));
        using var resume = JsonDocument.Parse(CodexMessages.ThreadResume(
            2,
            "/w",
            AgentModes.Default,
            "t1",
            instructions: expected));

        start.RootElement.GetProperty("params").GetProperty("developerInstructions").GetString().Should().Be(expected);
        resume.RootElement.GetProperty("params").GetProperty("developerInstructions").GetString().Should().Be(expected);
    }

    [Fact]
    public void TurnStart_Should_WriteTextInput_When_PromptIsGiven()
    {
        CodexMessages.TurnStart(3, "t1", "hi").Should().Be(
            """{"id":3,"method":"turn/start","params":{"threadId":"t1","input":[{"type":"text","text":"hi"}]}}""");
    }

    [Fact]
    public void TurnStart_Should_AppendLocalImages_When_ImagesAreAttached()
    {
        CodexMessages.TurnStart(3, "t1", "See", ["/a/shot.png"]).Should().Be(
            """{"id":3,"method":"turn/start","params":{"threadId":"t1","input":[{"type":"text","text":"See"},{"type":"localImage","path":"/a/shot.png"}]}}""");
    }

    [Fact]
    public void TurnStart_Should_OmitText_When_OnlyImagesAreSent()
    {
        CodexMessages.TurnStart(3, "t1", "", ["/a/shot.png"]).Should().Be(
            """{"id":3,"method":"turn/start","params":{"threadId":"t1","input":[{"type":"localImage","path":"/a/shot.png"}]}}""");
    }

    [Fact]
    public void TurnInterrupt_Should_WriteThreadAndTurn_When_Created()
    {
        CodexMessages.TurnInterrupt(4, "t1", "turn-1").Should().Be(
            """{"id":4,"method":"turn/interrupt","params":{"threadId":"t1","turnId":"turn-1"}}""");
    }

    [Fact]
    public void ApprovalDecision_Should_EchoRequestId_When_IdIsString()
    {
        using var id = JsonDocument.Parse("\"req-5\"");

        CodexMessages.ApprovalDecision(id.RootElement, "decline").Should().Be("""{"id":"req-5","result":{"decision":"decline"}}""");
    }

    [Fact]
    public void Error_Should_WriteCodeAndMessage_When_MethodIsUnknown()
    {
        using var id = JsonDocument.Parse("5");

        CodexMessages.Error(id.RootElement, -32601, "nope").Should().Be("""{"id":5,"error":{"code":-32601,"message":"nope"}}""");
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    [InlineData("""{"id":1,"method":5}""")]
    public void TryRead_Should_ReturnNull_When_LineIsNotAMessage(string line)
    {
        JsonLine.TryRead(line, CodexJsonContext.Default.JsonRpcMessage).Should().BeNull();
    }

    [Fact]
    public void TryRead_Should_KeepIdAndResult_When_ResponseArrives()
    {
        var message = JsonLine.TryRead("""{"result":{"thread":{"id":"t1"}},"id":7}""", CodexJsonContext.Default.JsonRpcMessage);

        message!.NumericId.Should().Be(7);
        message.Method.Should().BeNull();
        JsonLine.TryRead(message.Result, CodexJsonContext.Default.ThreadStartResult)!.Thread!.Id.Should().Be("t1");
    }
}
