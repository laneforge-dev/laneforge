using Laneforge.CommandLine;

namespace Laneforge.Cli.Commands.Usage;

[RegisterCommands]
internal sealed class UsageCommand
{
    [Command("")]
    public int Run() => CommandLineApp.NoCommand;
}
