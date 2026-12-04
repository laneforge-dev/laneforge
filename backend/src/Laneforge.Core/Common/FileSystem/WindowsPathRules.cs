using System.Runtime.Versioning;
using Laneforge.Core.Abstraction.FileSystem;

namespace Laneforge.Core.Common.FileSystem;

[SingletonService(typeof(IPathRules))]
[SupportedOSPlatform("windows")]
internal sealed class WindowsPathRules() : PathRules('\\', StringComparison.OrdinalIgnoreCase)
{
    protected override string NormalizeSeparators(string path) => path.Replace('/', '\\');

    protected override bool IsRoot(string path) =>
        path is "\\" or "\\\\" || (path.Length == 3 && path[1] == ':' && path[2] == '\\');
}
