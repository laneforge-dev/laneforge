using Laneforge.Common.Paths;

namespace Laneforge.Common.Abstraction.Paths;

public interface IPathRules
{
    StringComparison Comparison { get; }
    IEqualityComparer<string> PathComparer { get; }
    string Normalize(string path);
    PathKey Key(string path);
    bool AreSame(string first, string second);
    bool IsSameOrUnder(string path, string root);
    string? RelativeChildPath(string path, string root);
}
