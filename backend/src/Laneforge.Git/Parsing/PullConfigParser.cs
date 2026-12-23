namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class PullConfigParser : IGitParser<PullConfig>
{
    public PullConfig Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        var rebase = false;
        var fastForwardOnly = false;
        foreach (var range in output.Split((byte)'\n'))
        {
            var line = GitText.TrimLine(output[range]);
            var space = line.IndexOf((byte)' ');
            if (space < 0)
            {
                continue;
            }

            var key = line[..space];
            var value = GitText.TrimLine(line[(space + 1)..]);
            if (key.SequenceEqual("pull.rebase"u8))
            {
                rebase = value.SequenceEqual("true"u8) || value.SequenceEqual("merges"u8) || value.SequenceEqual("interactive"u8)
                         || value.SequenceEqual("i"u8) || value.SequenceEqual("m"u8);
            }
            else if (key.SequenceEqual("pull.ff"u8))
            {
                fastForwardOnly = value.SequenceEqual("only"u8);
            }
        }

        return new PullConfig(rebase, fastForwardOnly);
    }
}
