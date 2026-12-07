using Laneforge.Core.Agents.Observed;
using Laneforge.Core.Agents.Observed.Options;
using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Models;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Attachments;

public sealed class AttachmentPromptTextTests
{
    private static readonly Guid ReportId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid ShotId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly StoredAttachment Report = new(
        ReportId,
        "report (final).docx",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        1234,
        $"/data/attachments/s1/{ReportId:N}/report (final).docx");

    private static readonly StoredAttachment Shot = new(
        ShotId,
        "shot.png",
        "image/png",
        99,
        $"/data/attachments/s1/{ShotId:N}/shot.png");

    [Fact]
    public void Compose_Should_ReturnTextUnchanged_When_NoAttachments()
    {
        AttachmentPromptText.Compose("Fix it", []).Should().Be("Fix it");
    }

    [Fact]
    public void Compose_Should_AppendPathBlock_When_AttachmentsAreGiven()
    {
        AttachmentPromptText.Compose("Fix it\n", [Report]).Should().Be(
            $"""
             Fix it

             {AttachmentPromptText.Header}
             - report (final).docx (application/vnd.openxmlformats-officedocument.wordprocessingml.document, 1234 bytes): /data/attachments/s1/{ReportId:N}/report (final).docx
             """);
    }

    [Fact]
    public void Compose_Should_WriteOnlyBlock_When_TextIsEmpty()
    {
        AttachmentPromptText.Compose("", [Shot]).Should().StartWith(AttachmentPromptText.Header);
    }

    [Fact]
    public void Parse_Should_RestoreTextAndReferences_When_BlockWasComposed()
    {
        var (text, attachments) = AttachmentPromptText.Parse(AttachmentPromptText.Compose("Look at these", [Report, Shot]));

        text.Should().Be("Look at these");
        attachments.Should().Equal(
            Report.ToReference(AttachmentDelivery.Path),
            Shot.ToReference(AttachmentDelivery.Path));
    }

    [Fact]
    public void Parse_Should_KeepText_When_NoBlockIsPresent()
    {
        AttachmentPromptText.Parse("Attached files are great").Should().Be(("Attached files are great", Array.Empty<AttachmentReference>()));
    }

    [Fact]
    public void Parse_Should_KeepText_When_BlockIsMalformed()
    {
        var text = $"Hi\n\n{AttachmentPromptText.Header}\n- something odd";

        AttachmentPromptText.Parse(text).Text.Should().Be(text);
    }

    [Fact]
    public void ObservedTranscript_Should_CarryComposedBlock_When_QueuedMessageHadAttachments()
    {
        var source = new ClaudeCodeObservedSource(Options.Create(new ObservedSessionsOptions { ClaudeProjectsPath = Path.GetTempPath() }));
        var delivered = LiveMessageMarker.Format([AttachmentPromptText.Compose("See screenshot", [Shot])])
            .Replace("\n", "\\n", StringComparison.Ordinal);
        string[] lines =
        [
            $$$"""{"type":"user","sessionId":"s","isMeta":true,"message":{"role":"user","content":"Stop hook feedback:\n{{{delivered}}}"}}"""
        ];

        var prompt = source.Parse(lines).Events.Should().ContainSingle().Subject;
        var (text, attachments) = AttachmentPromptText.Parse(prompt.Text!);

        text.Should().Be("See screenshot");
        attachments.Should().Equal(Shot.ToReference(AttachmentDelivery.Path));
    }
}
