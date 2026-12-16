namespace Laneforge.Cli.Commands.Usage;

[RegisterCommands]
internal sealed class UsageCommand
{
    public const int NoCommand = -1;

    [Command("")]
    public int Run() => NoCommand;
}
