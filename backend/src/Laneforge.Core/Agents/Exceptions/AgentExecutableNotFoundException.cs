namespace Laneforge.Core.Agents.Exceptions;

internal sealed class AgentExecutableNotFoundException(string executableName)
    : Exception($"The '{executableName}' executable was not found. Set its path in the settings.")
{
    public string ExecutableName { get; } = executableName;
}
