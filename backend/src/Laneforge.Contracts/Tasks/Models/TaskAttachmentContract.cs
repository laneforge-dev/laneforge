namespace Laneforge.Contracts.Tasks.Models;

public sealed record TaskAttachmentContract(Guid Id, string Name, string MediaType, long SizeBytes);
