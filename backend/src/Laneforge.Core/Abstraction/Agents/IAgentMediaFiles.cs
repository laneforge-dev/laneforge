namespace Laneforge.Core.Abstraction.Agents;

internal interface IAgentMediaFiles
{
    bool IsFile(string path);

    byte[]? TryReadAllBytes(string path);
}
