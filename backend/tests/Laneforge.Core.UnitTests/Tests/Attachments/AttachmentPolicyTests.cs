using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Models;

namespace Laneforge.Core.UnitTests.Tests.Attachments;

public sealed class AttachmentPolicyTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("laneforge-policy-").FullName;

    public void Dispose() => Directory.Delete(_directory, true);

    [Fact]
    public void PdfPageCounter_Should_CountPlainPageObjects()
    {
        PdfPageCounter.Count(TestPdf.WithPages(3)).Should().Be(3);
    }

    [Fact]
    public void PdfPageCounter_Should_CountPagesInCompressedObjectStreams()
    {
        PdfPageCounter.Count(TestPdf.WithPages(7, compressPageObjects: true)).Should().Be(7);
    }

    [Fact]
    public void PdfPageCounter_Should_ReturnNull_When_NoPagesAreFound()
    {
        PdfPageCounter.Count("not a pdf"u8.ToArray()).Should().BeNull();
    }

    [Fact]
    public void ClaudePolicy_Should_SendImagesAndSmallPdfsNatively_And_OtherFilesByPath()
    {
        var image = Attachment("shot.png", "image/png", [1, 2, 3]);
        var pdf = Attachment("spec.pdf", AttachmentMediaTypes.Pdf, TestPdf.WithPages(2));
        var docx = Attachment("notes.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", [1]);
        var heic = Attachment("photo.heic", "image/heic", [1]);

        var planned = new ClaudeCodeAttachmentPolicy().Plan([image, pdf, docx, heic]);

        planned.Select(item => item.Delivery).Should().Equal(
            AttachmentDelivery.Native,
            AttachmentDelivery.Native,
            AttachmentDelivery.Path,
            AttachmentDelivery.Path);
    }

    [Fact]
    public void ClaudePolicy_Should_SendPdfByPath_When_ItHasTooManyPages()
    {
        var pdf = Attachment("book.pdf", AttachmentMediaTypes.Pdf, TestPdf.WithPages(ClaudeCodeAttachmentPolicy.MaxNativePdfPages + 1));

        new ClaudeCodeAttachmentPolicy().Plan([pdf]).Single().Delivery.Should().Be(AttachmentDelivery.Path);
    }

    [Fact]
    public void ClaudePolicy_Should_SendPdfByPath_When_PagesCannotBeCounted()
    {
        var pdf = Attachment("odd.pdf", AttachmentMediaTypes.Pdf, "%PDF-1.7 nothing here"u8.ToArray());

        new ClaudeCodeAttachmentPolicy().Plan([pdf]).Single().Delivery.Should().Be(AttachmentDelivery.Path);
    }

    [Fact]
    public void ClaudePolicy_Should_FallBackToPath_When_NativeContentExceedsRequestBudget()
    {
        var bytesPerImage = ClaudeCodeAttachmentPolicy.MaxNativeRequestBytes / 2;
        StoredAttachment[] images =
        [
            new(Guid.NewGuid(), "a.png", "image/png", bytesPerImage, "/a.png"),
            new(Guid.NewGuid(), "b.png", "image/png", bytesPerImage, "/b.png")
        ];

        new ClaudeCodeAttachmentPolicy().Plan(images).Select(item => item.Delivery).Should().Equal(
            AttachmentDelivery.Native,
            AttachmentDelivery.Path);
    }

    [Fact]
    public void CodexPolicy_Should_SendOnlyImagesNatively()
    {
        var image = Attachment("shot.webp", "image/webp", [1]);
        var pdf = Attachment("spec.pdf", AttachmentMediaTypes.Pdf, TestPdf.WithPages(1));

        new CodexAttachmentPolicy().Plan([image, pdf]).Select(item => item.Delivery).Should().Equal(
            AttachmentDelivery.Native,
            AttachmentDelivery.Path);
    }

    [Fact]
    public void Planner_Should_KeepPromptPlain_When_NoAttachments()
    {
        var planner = new AgentAttachmentPlanner([new ClaudeCodeAttachmentPolicy(), new CodexAttachmentPolicy()]);

        var prompt = planner.Plan(AgentVendor.Codex, "hi", []);

        prompt.AgentText.Should().Be("hi");
        prompt.NativeAttachments.Should().BeEmpty();
    }

    [Fact]
    public void Planner_Should_ComposePathBlockOnlyFromPathAttachments()
    {
        var planner = new AgentAttachmentPlanner([new ClaudeCodeAttachmentPolicy(), new CodexAttachmentPolicy()]);
        var image = Attachment("shot.png", "image/png", [1]);
        var zip = Attachment("logs.zip", "application/zip", [1]);

        var prompt = planner.Plan(AgentVendor.Codex, "See", [image, zip]);

        prompt.NativeAttachments.Should().Equal(image);
        prompt.AgentText.Should().Contain(zip.FilePath).And.NotContain(image.FilePath);
        prompt.References.Select(reference => reference.Delivery).Should().Equal(AttachmentDelivery.Native, AttachmentDelivery.Path);
    }

    private StoredAttachment Attachment(string name, string mediaType, byte[] content)
    {
        var path = Path.Combine(_directory, name);
        File.WriteAllBytes(path, content);
        return new StoredAttachment(Guid.NewGuid(), name, mediaType, content.Length, path);
    }
}
