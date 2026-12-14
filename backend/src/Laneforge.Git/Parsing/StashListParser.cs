namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class StashListParser : IGitParser<IReadOnlyList<StashHeader>>
{
    private const byte FieldSeparator = 0x1f;

    private static ReadOnlySpan<byte> WorkInProgress => "WIP on "u8;

    private static ReadOnlySpan<byte> On => "On "u8;

    private static ReadOnlySpan<byte> Colon => ": "u8;

    public IReadOnlyList<StashHeader> Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        List<StashHeader> stashes = [];
        Span<Range> fields = stackalloc Range[5];
        foreach (var range in output.Split((byte)'\n'))
        {
            var line = output[range];
            if (line.IsEmpty || GitText.SplitFields(line, fields, FieldSeparator) != 4)
            {
                continue;
            }

            GitText.TryParseDate(line[fields[3]], out var createdAt);
            var subject = line[fields[2]];
            var prefix = subject.StartsWith(WorkInProgress) ? WorkInProgress.Length : subject.StartsWith(On) ? On.Length : -1;
            var colon = prefix < 0 ? -1 : subject[prefix..].IndexOf(Colon);
            string? branch = colon < 0 ? null : GitText.Decode(subject.Slice(prefix, colon));
            var message = colon < 0 ? GitText.Decode(subject) : GitText.Decode(subject[(prefix + colon + Colon.Length)..]);
            stashes.Add(new StashHeader(GitText.Decode(line[fields[0]]), GitText.Decode(line[fields[1]]), branch, message, createdAt));
        }

        return stashes;
    }
}
