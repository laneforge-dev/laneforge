using static Laneforge.FakeAgents.Protocol;

namespace Laneforge.FakeAgents;

internal static class FakeGitHubCli
{
    public static int Run(string[] args)
    {
        if (args is ["--version", ..])
        {
            Send("gh version 2.63.0 (2026-11-01)");
            Send("https://github.com/cli/cli/releases/tag/v2.63.0");
            return 0;
        }

        if (args is ["auth", "status", ..])
        {
            Console.Error.WriteLine("Logged in to github.com");
            return 0;
        }

        return 1;
    }
}
