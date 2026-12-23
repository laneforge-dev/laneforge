using Laneforge.CommandLine;

namespace Laneforge.Migrations.Commands.Usage;

[RegisterCommands]
internal sealed class UsageCommand
{
    [Command("")]
    public int Run() => CommandLineApp.NoCommand;
}
