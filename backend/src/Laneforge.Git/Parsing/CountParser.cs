namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class CountParser : IGitParser<int>
{
    public int Parse(ReadOnlySpan<byte> output, GitParseContext context) =>
        context.ExitCode == 0 && GitText.TryParseInt(GitText.TrimLine(output), out var count) ? count : 0;
}
