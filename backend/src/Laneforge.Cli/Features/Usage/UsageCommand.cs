namespace Laneforge.Cli.Features.Usage;

[RegisterCommands]
internal sealed class UsageCommand
{
    [Command("")]
    public int Run() => CliApp.UsageErrorExitCode;
}
