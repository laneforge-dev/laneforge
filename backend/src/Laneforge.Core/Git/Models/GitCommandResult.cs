namespace Laneforge.Core.Git.Models;

internal sealed record GitCommandResult(int ExitCode, string StandardOutput, string StandardError)
{
    public bool Succeeded => ExitCode == 0;

    public string CombinedOutput =>
        string.Join('\n', new[] { StandardOutput.TrimEnd(), StandardError.TrimEnd() }.Where(part => part.Length > 0));
}
