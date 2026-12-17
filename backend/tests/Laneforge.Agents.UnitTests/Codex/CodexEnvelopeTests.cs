using System.Text;
using Laneforge.Agents.Codex.AppServer;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexEnvelopeTests
{
    [Fact]
    public void Response_reads_id_and_result()
    {
        var message = """{"id":7,"result":{"thread":{"id":"t"}}}"""u8;

        var envelope = CodexEnvelope.Read(message);

        envelope.Kind.Should().Be(CodexEnvelopeKind.Response);
        envelope.ResponseId.Should().Be(7);
        Encoding.UTF8.GetString(message[envelope.Body]).Should().Be("""{"thread":{"id":"t"}}""");
    }

    [Fact]
    public void Error_response_reads_code_and_message()
    {
        var message = """{"id":3,"error":{"code":-32600,"message":"no active turn to interrupt"}}"""u8;

        var envelope = CodexEnvelope.Read(message);
        var exception = CodexRpcException.From(envelope, message);

        envelope.Kind.Should().Be(CodexEnvelopeKind.ErrorResponse);
        envelope.ErrorCode.Should().Be(-32600);
        exception.Code.Should().Be(-32600);
        exception.Message.Should().Contain("no active turn");
    }

    [Fact]
    public void Notification_reads_known_method()
    {
        var envelope = CodexEnvelope.Read("""{"method":"turn/completed","params":{"turn":{"id":"x"}}}"""u8);

        envelope.Kind.Should().Be(CodexEnvelopeKind.Notification);
        envelope.Method.Should().Be(CodexMethod.TurnCompleted);
        envelope.RequestId.Should().BeNull();
    }

    [Fact]
    public void Notification_with_unknown_method_is_unknown()
    {
        var envelope = CodexEnvelope.Read("""{"method":"item/agentMessage/delta","params":{"delta":"x"}}"""u8);

        envelope.Kind.Should().Be(CodexEnvelopeKind.Notification);
        envelope.Method.Should().Be(CodexMethod.Unknown);
    }

    [Theory]
    [InlineData("""{"id":900,"method":"item/commandExecution/requestApproval","params":{}}""", "900")]
    [InlineData("""{"id":"file-900","method":"item/fileChange/requestApproval","params":{}}""", "\"file-900\"")]
    public void Server_request_keeps_raw_id(string json, string rawId)
    {
        var envelope = CodexEnvelope.Read(Encoding.UTF8.GetBytes(json));

        envelope.Kind.Should().Be(CodexEnvelopeKind.ServerRequest);
        envelope.RequestId!.Value.Raw.Should().Be(rawId);
    }

    [Fact]
    public void Garbage_is_invalid() =>
        CodexEnvelope.Read("not json"u8).Kind.Should().Be(CodexEnvelopeKind.Invalid);

    [Fact]
    public void Method_name_is_read_for_messages() =>
        CodexMethods.ReadName("""{"id":1,"method":"some/other"}"""u8).Should().Be("some/other");
}
