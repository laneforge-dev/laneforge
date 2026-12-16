using System.Text;
using System.Text.Json;
using Laneforge.Agents.Claude.Attachments;
using Laneforge.Agents.Claude.Sessions;
using Laneforge.Agents.Models.Attachments;
using Laneforge.Agents.Models.Sessions;
using Laneforge.Testing.Files;

namespace Laneforge.Agents.UnitTests.Claude;

public sealed class ClaudeAttachmentPlannerTests : IDisposable
{
    private readonly CountingBufferPool _pool = new();
    private readonly string _root = Directory.CreateTempSubdirectory("laneforge-attachments-").FullName;

    [Theory]
    [InlineData("image/png", AttachmentDelivery.Native)]
    [InlineData("image/bmp", AttachmentDelivery.Path)]
    [InlineData("text/plain", AttachmentDelivery.Path)]
    public void Only_supported_images_are_sent_natively(string mediaType, AttachmentDelivery expected) =>
        Plan(Attachment("file", mediaType, 10)).Should().ContainSingle().Which.Delivery.Should().Be(expected);

    [Theory]
    [InlineData(1, AttachmentDelivery.Native)]
    [InlineData(100, AttachmentDelivery.Native)]
    [InlineData(101, AttachmentDelivery.Path)]
    [InlineData(0, AttachmentDelivery.Path)]
    public void Pdfs_are_native_up_to_the_page_limit(int pages, AttachmentDelivery expected)
    {
        var path = Path.Combine(_root, "file.pdf");
        File.WriteAllText(path, "%PDF-1.7\n" + string.Concat(Enumerable.Repeat("<< /Type /Page >>\n", pages)));

        Plan(new AgentAttachment(Guid.NewGuid(), "file.pdf", path, "application/pdf", new FileInfo(path).Length))[0].Delivery.Should().Be(expected);
    }

    [Fact]
    public void Attachments_beyond_the_request_budget_fall_back_to_paths() =>
        Plan(Attachment("a", "image/png", 40L << 20), Attachment("b", "image/png", 40L << 20), Attachment("c", "image/png", 1024))
            .Select(planned => planned.Delivery).Should().Equal(AttachmentDelivery.Native, AttachmentDelivery.Path, AttachmentDelivery.Native);

    [Fact]
    public void Too_large_and_too_many_attachments_are_rejected()
    {
        var tooMany = Enumerable.Range(0, ClaudeAttachmentPlanner.MaxAttachments + 1).Select(index => Attachment($"{index}", "image/png", 1)).ToArray();

        ((Action)(() => Plan(Attachment("a", "image/png", ClaudeAttachmentPlanner.MaxFileBytes + 1)))).Should().Throw<AttachmentRejectedException>()
            .Which.Rejection.Should().Be(AttachmentRejection.TooLarge);
        ((Action)(() => Plan(tooMany))).Should().Throw<AttachmentRejectedException>().Which.Rejection.Should().Be(AttachmentRejection.TooMany);
    }

    [Fact]
    public async Task Message_with_native_files_uses_blocks_and_lists_the_other_paths()
    {
        var image = Path.Combine(_root, "a.png");
        await File.WriteAllBytesAsync(image, [1, 2, 3], TestContext.Current.CancellationToken);
        var plan = Plan(new AgentAttachment(Guid.NewGuid(), "a.png", image, "image/png", 3), Attachment("notes.txt", "text/plain", 5));

        var content = await ContentAsync("look", plan);

        content.GetArrayLength().Should().Be(2);
        content[0].GetProperty("text").GetString().Should().StartWith("look").And.Contain("notes.txt").And.NotContain("a.png");
        content[1].GetProperty("type").GetString().Should().Be("image");
        content[1].GetProperty("source").GetProperty("data").GetBytesFromBase64().Should().Equal(1, 2, 3);
    }

    [Fact]
    public async Task Plain_message_is_one_escaped_line()
    {
        const string text = "a\n\"b\"";
        using var message = await ClaudeMessages.UserMessageAsync(_pool, text, [], TestContext.Current.CancellationToken);

        Encoding.UTF8.GetString(message.WrittenSpan).Should().NotContain("\n");
        (await ContentAsync(text, [])).GetString().Should().Be(text);
    }

    public void Dispose() => TestDirectory.Delete(_root);

    private async Task<JsonElement> ContentAsync(string text, IReadOnlyList<PlannedAttachment> plan)
    {
        using var message = await ClaudeMessages.UserMessageAsync(_pool, text, plan, TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(message.WrittenSpan.ToArray());
        return document.RootElement.GetProperty("message").GetProperty("content").Clone();
    }

    private IReadOnlyList<PlannedAttachment> Plan(params AgentAttachment[] attachments) => ClaudeAttachmentPlanner.Plan(attachments, _pool);

    private AgentAttachment Attachment(string name, string mediaType, long size) => new(Guid.NewGuid(), name, Path.Combine(_root, name), mediaType, size);
}
