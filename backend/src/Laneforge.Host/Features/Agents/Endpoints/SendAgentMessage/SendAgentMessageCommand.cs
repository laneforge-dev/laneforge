namespace Laneforge.Host.Features.Agents.Endpoints.SendAgentMessage;

internal sealed record SendAgentMessageCommand(Guid AgentId, string Prompt, IReadOnlyList<Guid> AttachmentIds)
    : ICommand<AgentSessionContract>;
