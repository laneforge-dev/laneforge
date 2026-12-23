namespace Laneforge.App.Workspaces.LaneGit.Exceptions;

public sealed class PullRequestChecksFailingException(int number)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Checks failing", ErrorCodes.PullRequestChecksFailing, $"Checks of pull request #{number} are failing. Fix them before merging.")
{
    public int Number { get; } = number;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "number", number } };
}
