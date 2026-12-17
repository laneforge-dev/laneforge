namespace Laneforge.Agents.Models.Sessions;

public sealed record QueuedMessage(Guid Id, string Text, IReadOnlyList<AgentAttachment> Attachments, DateTimeOffset CreatedAt);
