namespace Laneforge.Core.Abstraction.Agents;

internal interface IAgentExecutableLocator
{
    string Resolve(string executableName, string? configuredPath);

    string? TryResolve(string executableName, string? configuredPath);
}
