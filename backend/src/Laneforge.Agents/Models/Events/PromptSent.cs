namespace Laneforge.Agents.Models.Events;

public sealed record PromptSent(string Text, IReadOnlyList<DeliveredAttachment> Attachments) : AgentEvent;
