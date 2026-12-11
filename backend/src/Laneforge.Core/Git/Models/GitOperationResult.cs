namespace Laneforge.Core.Git.Models;

internal sealed record GitOperationResult(
    GitOperationOutcome Outcome,
    string Output,
    IReadOnlyList<string> ConflictedFiles,
    bool ConflictsKept = false)
{
    public static GitOperationResult Succeeded(string output = "") => new(GitOperationOutcome.Succeeded, output, []);

    public static GitOperationResult Failed(string output) => new(GitOperationOutcome.Failed, output, []);

    public static GitOperationResult Conflict(string output, IReadOnlyList<string> files, bool kept) =>
        new(GitOperationOutcome.Conflict, output, files, kept);
}
