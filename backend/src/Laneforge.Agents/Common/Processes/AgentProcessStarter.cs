using Laneforge.Agents.Abstraction.Processes;

namespace Laneforge.Agents.Common.Processes;

[SingletonService(typeof(IAgentProcessStarter))]
internal sealed class AgentProcessStarter(IProcessRunner runner) : IAgentProcessStarter
{
    public IRunningProcess Start(AgentProcessStart start)
    {
        AgentsMetrics.ProcessStarted();
        return runner.Start(new ProcessRequest(start.Executable, start.Arguments)
        {
            WorkingDirectory = start.WorkingDirectory,
            Environment = start.Environment,
            EndsWithHost = true
        });
    }
}
