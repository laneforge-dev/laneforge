namespace Laneforge.Cli.Features.Agents;

[RegisterCommands]
internal sealed class AgentsCommand(HostClient host, TerminalWriter writer)
{
    /// <summary>List agents known to the running Laneforge app</summary>
    /// <param name="cancellationToken">Cancels the request</param>
    [Command("agents")]
    public async Task RunAsync(CancellationToken cancellationToken = default) =>
        await writer.WriteAsync(await host.GetAgentsAsync(cancellationToken), cancellationToken);
}
