namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class RevertedCommitsParser : IGitParser<IReadOnlyList<string>>
{
    private static ReadOnlySpan<byte> Prefix => "This reverts commit "u8;

    public IReadOnlyList<string> Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        List<string> reverted = [];
        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (var range in output.Split((byte)0x1e))
        {
            var record = output[range];
            var separator = record.IndexOf((byte)0);
            if (separator < 0)
            {
                continue;
            }

            var body = record[(separator + 1)..];
            foreach (var lineRange in body.Split((byte)'\n'))
            {
                var line = body[lineRange];
                if (!line.StartsWith(Prefix))
                {
                    continue;
                }

                var target = line[Prefix.Length..];
                var end = target.IndexOfAny(" .,\r"u8);
                if (end >= 0)
                {
                    target = target[..end];
                }

                if (target.Length is 40 or 64 && GitText.IsHex(target))
                {
                    var sha = GitText.Decode(target);
                    if (seen.Add(sha))
                    {
                        reverted.Add(sha);
                    }
                }
            }
        }

        return reverted;
    }
}
