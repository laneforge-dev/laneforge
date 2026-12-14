namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class LogParser(NameStatusParser nameStatus) : IGitParser<IReadOnlyList<GitCommit>>
{
    private const byte RecordSeparator = 0x1e;
    private const byte FieldSeparator = 0x1f;

    public IReadOnlyList<GitCommit> Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        List<GitCommit> commits = [];
        Span<Range> fields = stackalloc Range[5];
        foreach (var range in output.Split(RecordSeparator))
        {
            var record = output[range];
            if (record.IsEmpty)
            {
                continue;
            }

            var headerEnd = record.IndexOfAny((byte)0, (byte)'\n');
            var header = headerEnd < 0 ? record : record[..headerEnd];
            var rest = headerEnd < 0 ? ReadOnlySpan<byte>.Empty : record[(headerEnd + 1)..];
            if (GitText.SplitFields(header, fields, FieldSeparator) != 4)
            {
                continue;
            }

            GitText.TryParseDate(header[fields[3]], out var committedAt);
            commits.Add(new GitCommit(
                GitText.Decode(header[fields[0]]),
                GitText.Decode(header[fields[1]]),
                GitText.Decode(header[fields[2]]),
                committedAt,
                nameStatus.Parse(rest, context)));
        }

        return commits;
    }
}
