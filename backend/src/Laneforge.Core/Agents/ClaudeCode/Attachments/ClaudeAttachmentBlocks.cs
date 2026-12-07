using Laneforge.Core.Agents.ClaudeCode.Protocol.Requests;
using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Models;

namespace Laneforge.Core.Agents.ClaudeCode;

internal static class ClaudeAttachmentBlocks
{
    public static async Task<IReadOnlyList<ClaudeInputBlock>> ReadAsync(
        IReadOnlyList<StoredAttachment> attachments,
        CancellationToken cancellationToken)
    {
        var blocks = new List<ClaudeInputBlock>(attachments.Count);
        foreach (var attachment in attachments)
        {
            var source = new ClaudeBase64Source(
                attachment.MediaType,
                Convert.ToBase64String(await File.ReadAllBytesAsync(attachment.FilePath, cancellationToken)));
            blocks.Add(AttachmentMediaTypes.IsPdf(attachment.MediaType)
                ? new ClaudeInputDocumentBlock(source, attachment.Name)
                : new ClaudeInputImageBlock(source));
        }

        return blocks;
    }
}
