using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.Attachments.Endpoints.UploadAttachment;

public sealed record UploadAttachmentResponse(
    Guid Id,
    string Name,
    string MediaType,
    long SizeBytes,
    AgentAttachmentKindContract Kind);
