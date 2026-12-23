using static Laneforge.FakeAgents.Protocol;

namespace Laneforge.FakeAgents;

internal static class FakeGitHubCli
{
    public const string StateVariable = "FAKE_GH_STATE";

    public static int Run(string[] args)
    {
        var state = Environment.GetEnvironmentVariable(StateVariable);
        if (state is not null)
        {
            Directory.CreateDirectory(state);
            File.AppendAllText(Path.Combine(state, "calls.log"), string.Join(' ', args) + "\n");
        }

        return args switch
        {
            ["--version", ..] => Version(),
            ["auth", "status", ..] => AuthStatus(state),
            ["pr", "view", var branch, ..] => View(state, branch),
            ["pr", "list", "--head", var branch, ..] => List(state, branch),
            ["pr", "create", ..] => Create(state, args),
            ["pr", "merge", var number, var flag] => Merge(state, number, flag),
            ["issue", "list", ..] => IssueList(state),
            ["issue", "view", var number, ..] => IssueView(state, number),
            _ => 1
        };
    }

    private static int Version()
    {
        Send("gh version 2.63.0 (2026-11-01)");
        Send("https://github.com/cli/cli/releases/tag/v2.63.0");
        return 0;
    }

    private static int AuthStatus(string? state)
    {
        if (state is not null && File.Exists(Path.Combine(state, "auth-status-hangs")))
        {
            Thread.Sleep(Timeout.Infinite);
        }

        if (state is not null && File.Exists(Path.Combine(state, "signed-out")))
        {
            Console.Error.WriteLine("You are not logged into any GitHub hosts. To log in, run: gh auth login");
            return 1;
        }

        Send("github.com");
        Send("  ✓ Logged in to github.com account octo-test (keyring)");
        return 0;
    }

    private static int View(string? state, string branch)
    {
        if (SignedOut(state))
        {
            return 4;
        }

        var file = state is null ? null : Path.Combine(state, $"view-{branch}.json");
        if (file is null || !File.Exists(file))
        {
            Console.Error.WriteLine($"no pull requests found for branch \"{branch}\"");
            return 1;
        }

        Console.Out.Write(File.ReadAllText(file));
        return 0;
    }

    private static int List(string? state, string branch)
    {
        var file = state is null ? null : Path.Combine(state, $"list-{branch}.json");
        Console.Out.Write(file is not null && File.Exists(file) ? File.ReadAllText(file) : "[]");
        return 0;
    }

    private static int Create(string? state, string[] args)
    {
        if (SignedOut(state))
        {
            return 4;
        }

        var body = Console.In.ReadToEnd();
        if (state is not null)
        {
            File.WriteAllText(Path.Combine(state, "created-body.txt"), body);
            File.WriteAllText(Path.Combine(state, "created-args.txt"), string.Join('\n', args));
        }

        Send("Creating pull request");
        Send("https://github.com/laneforge-dev/sample/pull/42");
        return 0;
    }

    private static int Merge(string? state, string number, string flag)
    {
        if (SignedOut(state))
        {
            return 4;
        }

        if (state is not null && File.Exists(Path.Combine(state, $"missing-{number}")))
        {
            Console.Error.WriteLine($"GraphQL: Could not resolve to a PullRequest with the number of {number}. (repository.pullRequest)");
            return 1;
        }

        if (state is not null)
        {
            File.WriteAllText(Path.Combine(state, "merged.txt"), $"{number} {flag}");
        }

        return 0;
    }

    private static int IssueList(string? state)
    {
        if (SignedOut(state))
        {
            return 4;
        }

        var file = state is null ? null : Path.Combine(state, "issues.json");
        Console.Out.Write(file is not null && File.Exists(file) ? File.ReadAllText(file) : "[]");
        return 0;
    }

    private static int IssueView(string? state, string number)
    {
        if (SignedOut(state))
        {
            return 4;
        }

        var file = state is null ? null : Path.Combine(state, $"issue-{number}.json");
        if (file is null || !File.Exists(file))
        {
            Console.Error.WriteLine($"GraphQL: Could not resolve to an issue or pull request with the number of {number}. (repository.issue)");
            return 1;
        }

        Console.Out.Write(File.ReadAllText(file));
        return 0;
    }

    private static bool SignedOut(string? state)
    {
        if (state is null || !File.Exists(Path.Combine(state, "signed-out")))
        {
            return false;
        }

        Console.Error.WriteLine("To get started with GitHub CLI, please run:  gh auth login");
        return true;
    }
}
