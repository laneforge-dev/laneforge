using System.Runtime.Versioning;
using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.Common.Paths;

[SingletonService(typeof(IPathRules))]
[UnsupportedOSPlatform("windows")]
internal sealed class UnixPathRules() : PathRules(
    '/',
    OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal,
    OperatingSystem.IsMacOS() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal)
{
    protected override string NormalizePlatformPath(string path)
    {
        if (OperatingSystem.IsMacOS()
            && (IsPrivateAlias(path, "/private/var")
                || IsPrivateAlias(path, "/private/tmp")
                || IsPrivateAlias(path, "/private/etc")))
        {
            return path[8..];
        }

        return path;
    }

    protected override bool IsRoot(string path) => path == "/";

    private static bool IsPrivateAlias(string path, string alias) =>
        string.Equals(path, alias, StringComparison.Ordinal)
        || path.StartsWith(alias + '/', StringComparison.Ordinal);
}
