using Laneforge.Agents.Abstraction.Media;

namespace Laneforge.Agents.UnitTests.Media;

internal sealed class FakeMediaFiles(params string[] paths) : IAgentMediaFiles
{
    public bool IsFile(string path) => paths.Contains(path, StringComparer.Ordinal);

    public byte[]? TryReadAllBytes(string path) => IsFile(path) ? [0x89, 0x50, 0x4E, 0x47] : null;
}
