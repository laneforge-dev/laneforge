using static Laneforge.FakeAgents.Protocol;

namespace Laneforge.FakeAgents;

internal static class FakeArguments
{
    public static int Run(string[] args)
    {
        foreach (var argument in args)
        {
            Send($"\"{Escape(argument)}\"");
        }

        return 0;
    }
}
