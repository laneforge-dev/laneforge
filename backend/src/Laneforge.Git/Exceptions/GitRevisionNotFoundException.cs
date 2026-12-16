namespace Laneforge.Git.Exceptions;

public sealed class GitRevisionNotFoundException(string revision)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Revision not found", GitErrorCodes.RevisionNotFound, $"Revision '{revision}' does not exist.")
{
    public string Revision { get; } = revision;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "revision", revision } };
}
