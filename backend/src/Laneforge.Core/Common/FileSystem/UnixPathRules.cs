using System.Runtime.Versioning;
using Laneforge.Core.Abstraction.FileSystem;

namespace Laneforge.Core.Common.FileSystem;

[SingletonService(typeof(IPathRules))]
[UnsupportedOSPlatform("windows")]
internal sealed class UnixPathRules() : PathRules('/', StringComparison.Ordinal)
{
    protected override string NormalizeSeparators(string path) => path;

    protected override bool IsRoot(string path) => path == "/";
}
