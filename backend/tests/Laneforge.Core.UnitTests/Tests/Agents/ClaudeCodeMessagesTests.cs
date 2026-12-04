using System.Text.Json;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class ClaudeCodeMessagesTests
{
    [Fact]
    public void UserMessage_Should_WriteOneEscapedJsonLine_When_PromptHasQuotesAndNewlines()
    {
        const string prompt = "Fix \"this\"\nand that";

        var line = ClaudeCodeMessages.UserMessage(prompt);

        line.Should().NotContain("\n");
        using var document = JsonDocument.Parse(line);
        document.RootElement.GetProperty("type").GetString().Should().Be("user");
        document.RootElement.GetProperty("message").GetProperty("role").GetString().Should().Be("user");
        document.RootElement.GetProperty("message").GetProperty("content").GetString().Should().Be(prompt);
    }

    [Fact]
    public void UserMessage_Should_WriteTypeRoleAndContentInOrder_When_Created()
    {
        ClaudeCodeMessages.UserMessage("hi").Should().Be("""{"type":"user","message":{"role":"user","content":"hi"}}""");
    }

    [Fact]
    public void InterruptRequest_Should_WriteControlRequest_When_Created()
    {
        ClaudeCodeMessages.InterruptRequest("r1").Should().Be(
            """{"type":"control_request","request_id":"r1","request":{"subtype":"interrupt"}}""");
    }
}
