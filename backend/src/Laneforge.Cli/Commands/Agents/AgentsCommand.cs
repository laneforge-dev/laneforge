using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction;
using Laneforge.App.Sessions.List;
using Laneforge.App.Settings.Get;
using Laneforge.Cli.Commands.Agents.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Settings.Models;
using Mediator;

namespace Laneforge.Cli.Commands.Agents;

[RegisterCommands]
internal sealed class AgentsCommand(IAgentFactory agents, IStoreSchemaCheck schema, IServiceScopeFactory scopes, TerminalWriter writer)
{
    /// <summary>List the agents Laneforge supports and whether they are ready</summary>
    /// <param name="cancellationToken">Cancels the check</param>
    [Command("agents")]
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        var settings = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new GetSettingsQuery(), cancellationToken);
        IReadOnlyList<AgentOutput> output = await Task.WhenAll(agents.All.Select(agent => InspectAsync(agent, settings, cancellationToken)));
        await writer.WriteAsync(output, cancellationToken);
    }

    /// <summary>List the agent sessions stored by the Laneforge app</summary>
    /// <param name="cancellationToken">Cancels the request</param>
    [Command("agents sessions")]
    public async Task SessionsAsync(CancellationToken cancellationToken = default)
    {
        await schema.EnsureCurrentAsync(cancellationToken);
        await using var scope = scopes.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var sessions = new List<AgentSessionContract>();
        string? after = null;
        do
        {
            var page = await mediator.Send(new GetSessionsQuery(null, true, after, GetSessionsQuery.MaximumTake), cancellationToken);
            sessions.AddRange(page.Sessions);
            after = page.Next;
        }
        while (after is not null);

        IReadOnlyList<AgentSessionContract> output = sessions;
        await writer.WriteAsync(output, cancellationToken);
    }

    private static async Task<AgentOutput> InspectAsync(IAgent agent, SettingsContract settings, CancellationToken cancellationToken)
    {
        var id = agent.Descriptor.Id.Value;
        var path = settings.Agents.FirstOrDefault(entry => string.Equals(entry.AgentId, id, StringComparison.Ordinal))?.ExecutablePath;
        return AgentOutput.From(agent.Descriptor, await agent.Installation.InspectAsync(new AgentSettings(path), cancellationToken));
    }
}
