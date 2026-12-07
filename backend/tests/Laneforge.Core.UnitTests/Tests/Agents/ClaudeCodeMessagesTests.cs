using System.Text.Json;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Requests;
using Laneforge.Core.Attachments.Models;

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
    public void UserMessage_Should_KeepStringContent_When_NoNativeAttachments()
    {
        ClaudeCodeMessages.UserMessage("hi", []).Should().Be("""{"type":"user","message":{"role":"user","content":"hi"}}""");
    }

    [Fact]
    public void UserMessage_Should_WriteTextImageAndDocumentBlocks_When_AttachmentsAreNative()
    {
        ClaudeInputBlock[] attachments =
        [
            new ClaudeInputImageBlock(new ClaudeBase64Source("image/png", "iVBO")),
            new ClaudeInputDocumentBlock(new ClaudeBase64Source("application/pdf", "JVBE"), "spec.pdf")
        ];

        ClaudeCodeMessages.UserMessage("Look", attachments).Should().Be(
            """{"type":"user","message":{"role":"user","content":[{"type":"text","text":"Look"},{"type":"image","source":{"type":"base64","media_type":"image/png","data":"iVBO"}},{"type":"document","source":{"type":"base64","media_type":"application/pdf","data":"JVBE"},"title":"spec.pdf"}]}}""");
    }

    [Fact]
    public void UserMessage_Should_OmitTextBlock_When_OnlyAttachmentsAreSent()
    {
        ClaudeCodeMessages.UserMessage("", [new ClaudeInputImageBlock(new ClaudeBase64Source("image/gif", "R0lG"))]).Should().Be(
            """{"type":"user","message":{"role":"user","content":[{"type":"image","source":{"type":"base64","media_type":"image/gif","data":"R0lG"}}]}}""");
    }

    [Fact]
    public async Task ClaudeAttachmentBlocks_Should_EncodeStoredFiles()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory().FullName, "a.png");
        await File.WriteAllBytesAsync(path, [1, 2, 3], TestContext.Current.CancellationToken);

        var blocks = await ClaudeAttachmentBlocks.ReadAsync(
            [new StoredAttachment(Guid.NewGuid(), "a.png", "image/png", 3, path)],
            TestContext.Current.CancellationToken);

        blocks.Should().Equal(new ClaudeInputImageBlock(new ClaudeBase64Source("image/png", "AQID")));
    }

    [Fact]
    public void InterruptRequest_Should_WriteControlRequest_When_Created()
    {
        ClaudeCodeMessages.InterruptRequest("r1").Should().Be(
            """{"type":"control_request","request_id":"r1","request":{"subtype":"interrupt"}}""");
    }
}
