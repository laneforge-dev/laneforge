namespace Laneforge.Agents.Models.Attachments;

public sealed record AgentAttachmentRules(long MaxImageBytes, long MaxDocumentBytes, IReadOnlyList<string> NativeMediaTypes, int MaxAttachments);
