using Laneforge.Core.Attachments.Models;

namespace Laneforge.Core.Attachments;

[SingletonService]
internal sealed class AgentAttachmentPlanner(IEnumerable<IAgentAttachmentPolicy> policies)
{
    private readonly IReadOnlyDictionary<AgentVendor, IAgentAttachmentPolicy> _policies =
        policies.ToDictionary(policy => policy.Vendor);

    public AgentPrompt Plan(AgentVendor vendor, string text, IReadOnlyList<StoredAttachment> attachments) =>
        new(
            text,
            attachments.Count == 0
                ? []
                : _policies.TryGetValue(vendor, out var policy)
                    ? policy.Plan(attachments)
                    : AllByPath(attachments));

    public static AgentPrompt ByPath(string text, IReadOnlyList<StoredAttachment> attachments) => new(text, AllByPath(attachments));

    private static IReadOnlyList<PlannedAttachment> AllByPath(IReadOnlyList<StoredAttachment> attachments) =>
        [.. attachments.Select(attachment => new PlannedAttachment(attachment, AttachmentDelivery.Path))];
}
