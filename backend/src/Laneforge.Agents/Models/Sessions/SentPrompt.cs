namespace Laneforge.Agents.Models.Sessions;

public sealed record SentPrompt(IReadOnlyList<DeliveredAttachment> Attachments);
