namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class LeftRightCountParser : IGitParser<GitDivergence>
{
    public GitDivergence Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        var line = GitText.TrimLine(output);
        var separator = line.IndexOfAny((byte)'\t', (byte)' ');
        if (separator < 0
            || !GitText.TryParseInt(line[..separator], out var left)
            || !GitText.TryParseInt(GitText.TrimLine(line[(separator + 1)..]), out var right))
        {
            throw new FormatException("rev-list --left-right --count returned no counts.");
        }

        return new GitDivergence(left, right);
    }
}
