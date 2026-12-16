namespace Laneforge.App.Sessions.Share;

public sealed class SharedFileNotRegularException(string path)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Not a regular file", ErrorCodes.ShareNotRegularFile, $"'{path}' is a folder, not a file.")
{
    public string Path { get; } = path;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "path", path } };
}
