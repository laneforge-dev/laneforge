using Laneforge.Core.Abstraction.Common;

namespace Laneforge.Core.Agents.Exceptions;

internal sealed class AgentExecutableNotFoundException(string executableName)
    : Exception($"The '{executableName}' executable was not found. Set its path in the settings."), ILaneforgeException
{
    public string ExecutableName { get; } = executableName;
}
