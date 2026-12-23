namespace Laneforge.Agents.Models.Sessions;

public sealed record DeliveredAttachment(Guid Id, string Name, string MediaType, long Size, AttachmentDelivery Delivery);
