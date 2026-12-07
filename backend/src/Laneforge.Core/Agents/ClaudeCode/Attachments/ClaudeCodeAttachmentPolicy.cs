using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Models;

namespace Laneforge.Core.Agents.ClaudeCode;

internal sealed class ClaudeCodeAttachmentPolicy : IAgentAttachmentPolicy
{
    public const int MaxNativePdfPages = 100;

    public const long MaxNativePdfBytes = 32L * 1024 * 1024;

    public const long MaxNativeRequestBytes = 96L * 1024 * 1024;

    private const double Base64Growth = 4.0 / 3.0;

    public AgentVendor Vendor => AgentVendor.ClaudeCode;

    public IReadOnlyList<PlannedAttachment> Plan(IReadOnlyList<StoredAttachment> attachments)
    {
        var nativeBytes = 0L;
        var planned = new List<PlannedAttachment>(attachments.Count);
        foreach (var attachment in attachments)
        {
            var encodedBytes = (long)Math.Ceiling(attachment.SizeBytes * Base64Growth);
            var native = CanSendNatively(attachment) && nativeBytes + encodedBytes <= MaxNativeRequestBytes;
            if (native)
            {
                nativeBytes += encodedBytes;
            }

            planned.Add(new PlannedAttachment(attachment, native ? AttachmentDelivery.Native : AttachmentDelivery.Path));
        }

        return planned;
    }

    private static bool CanSendNatively(StoredAttachment attachment) =>
        attachment.Kind == AttachmentKind.Image
        || (AttachmentMediaTypes.IsPdf(attachment.MediaType)
            && attachment.SizeBytes <= MaxNativePdfBytes
            && PdfPageCounter.Count(attachment.FilePath) is <= MaxNativePdfPages);
}
