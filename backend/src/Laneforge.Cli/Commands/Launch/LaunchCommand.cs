using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Launcher;
using Laneforge.App.Abstraction.Live;

namespace Laneforge.Cli.Commands.Launch;

[SingletonService]
internal sealed class LaunchCommand(IAgentFactory agents, ILiveApp live)
{
    public const string Name = "launch";

    public async Task<int> RunAsync(string agentId, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        IAgent agent;
        try
        {
            agent = agents.Get(new AgentId(agentId));
        }
        catch (AgentNotFoundException exception)
        {
            await Console.Error.WriteLineAsync(exception.Message);
            return 1;
        }

        var request = new AgentLaunchRequest(arguments, Environment.CurrentDirectory, AgentSettings.Default);
        return await agent.Launcher.LaunchAsync(request, new RemoteLauncherHost(live), cancellationToken);
    }
}
