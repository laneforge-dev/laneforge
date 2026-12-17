namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class ForEachRefParser : IGitParser<ForEachRefResult>
{
    private static ReadOnlySpan<byte> HeadsPrefix => "refs/heads/"u8;

    private static ReadOnlySpan<byte> OriginHead => "refs/remotes/origin/HEAD"u8;

    private static ReadOnlySpan<byte> OriginPrefix => "refs/remotes/origin/"u8;

    public ForEachRefResult Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        List<GitRef> branches = [];
        string? current = null;
        string? originHead = null;
        Span<Range> fields = stackalloc Range[6];
        foreach (var lineRange in output.Split((byte)'\n'))
        {
            var line = output[lineRange];
            if (line.IsEmpty || GitText.SplitFields(line, fields, (byte)0) < 5)
            {
                continue;
            }

            var name = line[fields[1]];
            if (name.SequenceEqual(OriginHead))
            {
                var symref = line[fields[4]];
                if (symref.StartsWith(OriginPrefix))
                {
                    originHead = GitText.Decode(symref[OriginPrefix.Length..]);
                }

                continue;
            }

            if (!name.StartsWith(HeadsPrefix))
            {
                continue;
            }

            var branch = GitText.Decode(name[HeadsPrefix.Length..]);
            DateTimeOffset? committedAt = GitText.TryParseDate(line[fields[3]], out var parsed) ? parsed : null;
            branches.Add(new GitRef(branch, GitText.Decode(line[fields[2]]), committedAt));
            var marker = line[fields[0]];
            if (marker.Length == 1 && marker[0] == (byte)'*')
            {
                current = branch;
            }
        }

        return new ForEachRefResult(branches, current, originHead);
    }
}
