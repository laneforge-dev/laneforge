namespace Laneforge.Core.Attachments.Models;

internal sealed record AttachmentReference(Guid Id, string Name, string MediaType, long SizeBytes, AttachmentDelivery Delivery);
