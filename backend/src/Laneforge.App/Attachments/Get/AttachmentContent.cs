namespace Laneforge.App.Attachments.Get;

public sealed record AttachmentContent(string Name, string MediaType, long SizeBytes, bool IsImage, Stream Content);
