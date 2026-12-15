namespace Laneforge.App.Media;

internal sealed class MediaFileMissingException(Guid mediaId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "File no longer exists", ErrorCodes.MediaFileMissing, $"The file of media '{mediaId}' no longer exists.", null);
