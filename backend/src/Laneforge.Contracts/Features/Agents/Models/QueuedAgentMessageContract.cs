namespace Laneforge.Contracts.Features.Agents.Models;

public sealed record QueuedAgentMessageContract(
    Guid Id,
    string Text,
    DateTimeOffset CreatedAt,
    IReadOnlyList<AgentAttachmentContract> Attachments,
    QueuedAgentMessageStateContract State,
    DateTimeOffset UpdatedAt);
