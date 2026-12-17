using Laneforge.Agents.Common.Processes;

namespace Laneforge.Agents.Abstraction.Processes;

internal interface IAgentProcessStarter
{
    IRunningProcess Start(AgentProcessStart start);
}
