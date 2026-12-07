using Laneforge.Core.Attachments.Models;

namespace Laneforge.Core.Abstraction.Agents;

[RegisterImplementations(RegistrationLifetime.Singleton)]
internal interface IAgentAttachmentPolicy
{
    AgentVendor Vendor { get; }

    IReadOnlyList<PlannedAttachment> Plan(IReadOnlyList<StoredAttachment> attachments);
}
