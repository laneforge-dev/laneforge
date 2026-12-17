using Laneforge.Agents.Common.Attachments;

namespace Laneforge.Agents.Codex.Attachments;

internal static class CodexAttachmentPlanner
{
    public const long MaxFileBytes = 50L * 1024 * 1024;
    public const int MaxAttachments = 20;

    public static AgentAttachmentRules Rules { get; } = new(MaxFileBytes, MaxFileBytes, AttachmentMediaTypes.NativeImages, MaxAttachments);

    public static IReadOnlyList<PlannedAttachment> Plan(IReadOnlyList<AgentAttachment> attachments)
    {
        if (attachments.Count == 0)
        {
            return [];
        }

        if (attachments.Count > MaxAttachments)
        {
            throw new AttachmentRejectedException(attachments[MaxAttachments].Name, AttachmentRejection.TooMany, $"At most {MaxAttachments} attachments can be sent at once.", MaxAttachments);
        }

        var planned = new PlannedAttachment[attachments.Count];
        for (var index = 0; index < attachments.Count; index++)
        {
            var attachment = attachments[index];
            if (attachment.Size > MaxFileBytes)
            {
                throw new AttachmentRejectedException(attachment.Name, AttachmentRejection.TooLarge, "The file is larger than 50 MB, the limit for one file.", MaxFileBytes);
            }

            planned[index] = new PlannedAttachment(attachment, AttachmentMediaTypes.IsNativeImage(attachment.MediaType) ? AttachmentDelivery.Native : AttachmentDelivery.Path);
        }

        return planned;
    }
}
