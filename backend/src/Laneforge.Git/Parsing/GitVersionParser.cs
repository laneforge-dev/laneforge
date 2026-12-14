namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class GitVersionParser : IGitParser<Version?>
{
    private static ReadOnlySpan<byte> Prefix => "git version "u8;

    public Version? Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        var text = GitText.TrimLine(output);
        if (context.ExitCode != 0 || !text.StartsWith(Prefix))
        {
            return null;
        }

        return VersionNumbers.Parse(text[Prefix.Length..]);
    }
}
