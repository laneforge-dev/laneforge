namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class SingleLineParser : IGitParser<string?>
{
    public string? Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        if (context.ExitCode != 0)
        {
            return null;
        }

        var text = GitText.TrimLine(output);
        return text.IsEmpty ? null : GitText.Decode(text);
    }
}
