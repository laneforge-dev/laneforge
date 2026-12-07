using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Models;

namespace Laneforge.Core.Agents.Models;

internal sealed record AgentPrompt(string Text, IReadOnlyList<PlannedAttachment> Attachments)
{
    public IReadOnlyList<StoredAttachment> NativeAttachments =>
        [.. Attachments.Where(planned => planned.Delivery == AttachmentDelivery.Native).Select(planned => planned.Attachment)];

    public string AgentText => AttachmentPromptText.Compose(
        Text,
        [.. Attachments.Where(planned => planned.Delivery == AttachmentDelivery.Path).Select(planned => planned.Attachment)]);

    public IReadOnlyList<AttachmentReference> References =>
        [.. Attachments.Select(planned => planned.Attachment.ToReference(planned.Delivery))];

    public static implicit operator AgentPrompt(string text) => new(text, []);
}
