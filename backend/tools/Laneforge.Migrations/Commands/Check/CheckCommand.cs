using Laneforge.Migrations.Abstraction.Ef;

namespace Laneforge.Migrations.Commands.Check;

[RegisterCommands]
internal sealed class CheckCommand(IDotnetEf ef, TerminalStreams streams)
{
    /// <summary>Fail when the entity model has changes that no migration covers</summary>
    /// <param name="cancellationToken">Cancels the check</param>
    [Command("check")]
    public async Task<int> RunAsync(CancellationToken cancellationToken = default)
    {
        var result = await ef.RunAsync(["migrations", "has-pending-model-changes"], cancellationToken);
        await result.WriteToAsync(streams);
        return result.ExitCode;
    }
}
