namespace Laneforge.Git.Abstraction.Parsing;

internal interface IGitParser<out TResult>
{
    TResult Parse(ReadOnlySpan<byte> output, GitParseContext context);
}
