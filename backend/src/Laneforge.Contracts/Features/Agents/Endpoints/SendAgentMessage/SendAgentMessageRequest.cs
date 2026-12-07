namespace Laneforge.Contracts.Features.Agents.Endpoints.SendAgentMessage;

public sealed record SendAgentMessageRequest(string Prompt, IReadOnlyList<Guid>? AttachmentIds = null);
