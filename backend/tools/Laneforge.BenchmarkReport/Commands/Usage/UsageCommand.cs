using Laneforge.CommandLine;

namespace Laneforge.BenchmarkReport.Commands.Usage;

[RegisterCommands]
internal sealed class UsageCommand
{
    [Command("")]
    public int Run() => CommandLineApp.NoCommand;
}
