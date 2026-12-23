using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.Contracts.Attachments.Responses;

public sealed record UploadAttachmentResponse(
    Guid Id,
    string Name,
    string MediaType,
    long SizeBytes,
    AgentAttachmentKindContract Kind);
