using Laneforge.Core.Attachments.Models;

namespace Laneforge.Core.Agents.Codex;

internal sealed class CodexAttachmentPolicy : IAgentAttachmentPolicy
{
    public AgentVendor Vendor => AgentVendor.Codex;

    public IReadOnlyList<PlannedAttachment> Plan(IReadOnlyList<StoredAttachment> attachments) =>
    [
        .. attachments.Select(attachment => new PlannedAttachment(
            attachment,
            attachment.Kind == AttachmentKind.Image ? AttachmentDelivery.Native : AttachmentDelivery.Path))
    ];
}
