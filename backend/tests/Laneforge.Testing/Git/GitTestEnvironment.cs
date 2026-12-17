namespace Laneforge.Testing.Git;

public static class GitTestEnvironment
{
    public static IReadOnlyDictionary<string, string> Variables { get; } = new Dictionary<string, string>
    {
        ["GIT_CONFIG_GLOBAL"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null",
        ["GIT_CONFIG_NOSYSTEM"] = "1",
        ["GIT_AUTHOR_NAME"] = "Laneforge Test",
        ["GIT_AUTHOR_EMAIL"] = "test@laneforge.dev",
        ["GIT_COMMITTER_NAME"] = "Laneforge Test",
        ["GIT_COMMITTER_EMAIL"] = "test@laneforge.dev"
    };
}
