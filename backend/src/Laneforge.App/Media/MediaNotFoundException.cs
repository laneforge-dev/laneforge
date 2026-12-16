namespace Laneforge.App.Media;

internal sealed class MediaNotFoundException(Guid mediaId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Media not found", ErrorCodes.MediaNotFound, $"No media with ID '{mediaId}' exists for this agent.", null)
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "mediaId", mediaId } };
}
