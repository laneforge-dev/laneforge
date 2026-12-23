using Laneforge.CommandLine.Errors;
using Laneforge.CommandLine.Output;

namespace Laneforge.CommandLine;

public static class CommandLineApp
{
    public const int NoCommand = -1;

    public static async Task<int> RunAsync(string[] args, TerminalStreams streams, Func<string[], Task> run)
    {
        await run(args);
        if (Environment.ExitCode != NoCommand)
        {
            return Environment.ExitCode;
        }

        await streams.Error.WriteLineAsync(args.Length == 0
            ? "Required command was not provided."
            : $"Unrecognized command or argument '{args[0]}'.");
        await run(["--help"]);
        return CommandExitCodes.Usage;
    }
}
