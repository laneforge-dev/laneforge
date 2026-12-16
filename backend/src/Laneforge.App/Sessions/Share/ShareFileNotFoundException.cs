namespace Laneforge.App.Sessions.Share;

public sealed class ShareFileNotFoundException(string message, ShareFileProblem problem, string path, string? detail = null)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Shared file not found", ErrorCodes.ShareFileNotFound, message)
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { ErrorValues.Reason, problem.ToText() }, { "path", path }, { ErrorValues.Detail, detail } };
}
