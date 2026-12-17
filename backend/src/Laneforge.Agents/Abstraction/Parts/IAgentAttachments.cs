namespace Laneforge.Agents.Abstraction.Parts;

public interface IAgentAttachments
{
    AgentAttachmentRules Rules { get; }
    IReadOnlyList<PlannedAttachment> Plan(IReadOnlyList<AgentAttachment> attachments);
}
