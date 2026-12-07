using Laneforge.Core.Attachments.Models;

namespace Laneforge.Host.Features.LiveSessions.Models;

internal sealed record QueuedLiveMessage(
    Guid Id,
    string Text,
    DateTimeOffset CreatedAt,
    IReadOnlyList<StoredAttachment> Attachments);
