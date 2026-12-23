namespace Laneforge.App.Media;

internal sealed class MediaFileMissingException(Guid mediaId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "File no longer exists", ErrorCodes.MediaFileMissing, "This file no longer exists.", null)
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "mediaId", mediaId } };
}
