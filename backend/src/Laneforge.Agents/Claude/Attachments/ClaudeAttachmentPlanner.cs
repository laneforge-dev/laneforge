using Laneforge.Agents.Common.Attachments;

namespace Laneforge.Agents.Claude.Attachments;

internal static class ClaudeAttachmentPlanner
{
    public const int MaxNativePdfPages = 100;
    public const long MaxNativePdfBytes = 32L * 1024 * 1024;
    public const long MaxNativeRequestBytes = 96L * 1024 * 1024;
    public const long MaxFileBytes = 50L * 1024 * 1024;
    public const int MaxAttachments = 20;

    public static AgentAttachmentRules Rules { get; } = new(
        MaxFileBytes,
        MaxFileBytes,
        [.. AttachmentMediaTypes.NativeImages, AttachmentMediaTypes.Pdf],
        MaxAttachments);

    public static IReadOnlyList<PlannedAttachment> Plan(IReadOnlyList<AgentAttachment> attachments, IBufferPool pool)
    {
        if (attachments.Count == 0)
        {
            return [];
        }

        if (attachments.Count > MaxAttachments)
        {
            throw new AttachmentRejectedException(attachments[MaxAttachments].Name, AttachmentRejection.TooMany, $"At most {MaxAttachments} attachments can be sent at once.", MaxAttachments);
        }

        var nativeBytes = 0L;
        var planned = new PlannedAttachment[attachments.Count];
        for (var index = 0; index < attachments.Count; index++)
        {
            var attachment = attachments[index];
            if (attachment.Size > MaxFileBytes)
            {
                throw new AttachmentRejectedException(attachment.Name, AttachmentRejection.TooLarge, "The file is larger than 50 MB, the limit for one file.", MaxFileBytes);
            }

            var encodedBytes = (attachment.Size + 2) / 3 * 4;
            var native = CanSendNatively(attachment, pool) && nativeBytes + encodedBytes <= MaxNativeRequestBytes;
            if (native)
            {
                nativeBytes += encodedBytes;
            }

            planned[index] = new PlannedAttachment(attachment, native ? AttachmentDelivery.Native : AttachmentDelivery.Path);
        }

        return planned;
    }

    private static bool CanSendNatively(AgentAttachment attachment, IBufferPool pool) =>
        AttachmentMediaTypes.IsNativeImage(attachment.MediaType)
        || (AttachmentMediaTypes.IsPdf(attachment.MediaType)
            && attachment.Size <= MaxNativePdfBytes
            && PdfPageCounter.Count(attachment.Path, pool) is <= MaxNativePdfPages);
}
