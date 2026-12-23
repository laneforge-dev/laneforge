using Laneforge.Agents.Models.Events;

namespace Laneforge.App.Media;

internal sealed record PreparedMediaCapture(AgentMediaCapture Capture, string Name, string MediaType, string? BlobId, string? Path, long? SizeBytes, Guid? MediaId);
