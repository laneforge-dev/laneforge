namespace Laneforge.App.Media;

internal sealed class MediaNotFoundException(Guid mediaId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Media not found", ErrorCodes.MediaNotFound, $"No media with ID '{mediaId}' exists for this agent.", null);
