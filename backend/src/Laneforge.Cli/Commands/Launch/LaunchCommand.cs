using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Launcher;
using Laneforge.App.Abstraction.Live;

namespace Laneforge.Cli.Commands.Launch;

[RegisterCommands]
[SingletonService]
internal sealed class LaunchCommand(IAgentFactory agents, ILiveApp live)
{
    public const string Name = "launch";

    /// <summary>Start an agent in this terminal so Laneforge can take the session over; further arguments go to the agent</summary>
    /// <param name="agentId">Agent id, for example claude-code</param>
    /// <param name="cancellationToken">Stops the launcher</param>
    [Command(Name)]
    public Task<int> StartAsync([Argument] string agentId, CancellationToken cancellationToken = default) =>
        RunAsync(agentId, [], cancellationToken);

    internal Task<int> RunAsync(string agentId, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var request = new AgentLaunchRequest(arguments, Environment.CurrentDirectory, AgentSettings.Default);
        return agents.Get(new AgentId(agentId)).Launcher.LaunchAsync(request, new RemoteLauncherHost(live), cancellationToken);
    }
}
