namespace Laneforge.FakeAgents;

internal static class FakeEditor
{
    public static int Run(string[] args)
    {
        if (args.Length < 2)
        {
            return 64;
        }

        File.WriteAllLines(args[0], args[1..]);
        return 0;
    }
}
