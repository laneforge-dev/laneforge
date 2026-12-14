namespace Laneforge.App.Sessions.Share;

public sealed class ShareFileNotFoundException(string message)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Shared file not found", ErrorCodes.ShareFileNotFound, message);
