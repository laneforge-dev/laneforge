namespace Laneforge.Agents.Abstraction.Media;

internal interface IAgentMediaFiles
{
    bool IsFile(string path);
    byte[]? TryReadAllBytes(string path);
}
