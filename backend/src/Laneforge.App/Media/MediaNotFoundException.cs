namespace Laneforge.App.Media;

internal sealed class MediaNotFoundException(Guid mediaId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Media not found", ErrorCodes.MediaNotFound, "This output no longer exists.", null)
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "mediaId", mediaId } };
}
