namespace Laneforge.Agents.Models.Sessions;

public sealed record AgentPrompt(string Text, IReadOnlyList<AgentAttachment> Attachments);
