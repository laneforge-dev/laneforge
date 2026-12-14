using System.Runtime.Versioning;
using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.Common.Paths;

[SingletonService(typeof(IPathRules))]
[SupportedOSPlatform("windows")]
internal sealed class WindowsPathRules() : PathRules('\\', StringComparison.OrdinalIgnoreCase, StringComparer.OrdinalIgnoreCase)
{
    protected override string NormalizePlatformPath(string path) => path.Replace('/', '\\');

    protected override bool IsRoot(string path) =>
        path is "\\" or "\\\\" || (path.Length == 3 && path[1] == ':' && path[2] == '\\');
}
