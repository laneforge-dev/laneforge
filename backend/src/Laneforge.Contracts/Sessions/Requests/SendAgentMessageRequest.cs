namespace Laneforge.Contracts.Sessions.Requests;

public sealed record SendAgentMessageRequest(string Prompt, IReadOnlyList<Guid>? AttachmentIds = null);
