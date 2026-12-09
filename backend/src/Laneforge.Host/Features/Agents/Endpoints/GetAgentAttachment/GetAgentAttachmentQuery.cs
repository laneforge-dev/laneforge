using Laneforge.Core.Attachments.Models;

namespace Laneforge.Host.Features.Agents.Endpoints.GetAgentAttachment;

internal sealed record GetAgentAttachmentQuery(Guid AgentId, Guid AttachmentId) : IQuery<AttachmentContent>;
