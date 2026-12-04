namespace Laneforge.Core.Abstraction.FileSystem;

internal interface IPathRules
{
    StringComparison Comparison { get; }

    string Normalize(string path);

    bool AreSame(string first, string second);

    bool IsSameOrUnder(string path, string root);

    string? RelativeChildPath(string path, string root);
}
