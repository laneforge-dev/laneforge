namespace Laneforge.Git.Parsing;

internal readonly record struct GitParseContext(int ExitCode)
{
    public static GitParseContext Success { get; } = new(0);
}
