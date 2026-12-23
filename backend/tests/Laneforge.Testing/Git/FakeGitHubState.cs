using Laneforge.Testing.Files;

namespace Laneforge.Testing.Git;

public sealed class FakeGitHubState : IDisposable
{
    public const string Variable = "FAKE_GH_STATE";

    public FakeGitHubState()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "laneforge-tests", "gh-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public FakeGitHubState SignedOut()
    {
        File.WriteAllText(System.IO.Path.Combine(Path, "signed-out"), string.Empty);
        return this;
    }

    public FakeGitHubState HangingAuthStatus()
    {
        File.WriteAllText(System.IO.Path.Combine(Path, "auth-status-hangs"), string.Empty);
        return this;
    }

    public FakeGitHubState WithPullRequest(string branch, string json)
    {
        File.WriteAllText(System.IO.Path.Combine(Path, $"view-{branch}.json"), json);
        return this;
    }

    public FakeGitHubState WithListedPullRequest(string branch, string json)
    {
        File.WriteAllText(System.IO.Path.Combine(Path, $"list-{branch}.json"), json);
        return this;
    }

    public FakeGitHubState WithIssues(string json)
    {
        File.WriteAllText(System.IO.Path.Combine(Path, "issues.json"), json);
        return this;
    }

    public FakeGitHubState WithIssue(int number, string json)
    {
        File.WriteAllText(System.IO.Path.Combine(Path, $"issue-{number}.json"), json);
        return this;
    }

    public FakeGitHubState WithMissingPullRequest(int number)
    {
        File.WriteAllText(System.IO.Path.Combine(Path, $"missing-{number}"), string.Empty);
        return this;
    }

    public IReadOnlyList<string> Calls
    {
        get
        {
            var log = System.IO.Path.Combine(Path, "calls.log");
            return File.Exists(log) ? File.ReadAllLines(log) : [];
        }
    }

    public string? Read(string name)
    {
        var file = System.IO.Path.Combine(Path, name);
        return File.Exists(file) ? File.ReadAllText(file) : null;
    }

    public void Dispose()
    {
        try
        {
            TestDirectory.Delete(Path);
        }
        catch (IOException)
        {
        }
    }
}
