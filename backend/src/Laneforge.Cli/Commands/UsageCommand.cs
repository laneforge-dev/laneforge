namespace Laneforge.Cli.Commands;

[RegisterCommands]
internal sealed class UsageCommand
{
    [Command("")]
    public int Run() => CliApp.UsageErrorExitCode;
}
