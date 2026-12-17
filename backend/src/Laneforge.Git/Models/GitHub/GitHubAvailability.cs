namespace Laneforge.Git.Models.GitHub;

[EnumText]
public enum GitHubAvailability
{
    [Text("available")] Available,
    [Text("no-github-remote")] NoGitHubRemote,
    [Text("cli-missing")] CliMissing,
    [Text("signed-out")] SignedOut
}
