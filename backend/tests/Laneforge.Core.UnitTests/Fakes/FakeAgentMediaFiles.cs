using Laneforge.Core.Abstraction.Agents;

namespace Laneforge.Core.UnitTests.Fakes;

internal sealed class FakeAgentMediaFiles(params string[] files) : IAgentMediaFiles
{
    private readonly HashSet<string> _files = new(files, OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    public bool IsFile(string path) => _files.Contains(path);

    public byte[]? TryReadAllBytes(string path) => _files.Contains(path) ? TestImages.Png : null;
}
