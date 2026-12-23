namespace Laneforge.Agents.Common.Messages;

internal sealed record ParsedPromptText(string Text, IReadOnlyList<DeliveredAttachment> Attachments);
