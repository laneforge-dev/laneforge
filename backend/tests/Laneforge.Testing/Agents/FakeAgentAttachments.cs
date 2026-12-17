using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Attachments;
using Laneforge.Agents.Models.Sessions;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentAttachments : IAgentAttachments
{
    public AgentAttachmentRules Rules { get; set; } = new(5 * 1024 * 1024, 32 * 1024 * 1024, ["image/png", "image/jpeg"], 10);

    public IReadOnlyList<PlannedAttachment> Plan(IReadOnlyList<AgentAttachment> attachments) =>
        [.. attachments.Select(attachment => new PlannedAttachment(attachment,
            Rules.NativeMediaTypes.Contains(attachment.MediaType) ? AttachmentDelivery.Native : AttachmentDelivery.Path))];
}
