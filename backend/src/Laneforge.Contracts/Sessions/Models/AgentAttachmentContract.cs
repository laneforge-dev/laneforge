namespace Laneforge.Contracts.Sessions.Models;

public sealed record AgentAttachmentContract(
    Guid Id,
    string Name,
    string MediaType,
    long SizeBytes,
    AgentAttachmentKindContract Kind,
    AgentAttachmentDeliveryContract Delivery);
