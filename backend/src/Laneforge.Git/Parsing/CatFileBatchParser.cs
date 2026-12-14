namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class CatFileBatchParser : IGitParser<IReadOnlyList<CatFileObject>>
{
    private static ReadOnlySpan<byte> MissingSuffix => " missing"u8;

    private static ReadOnlySpan<byte> AmbiguousSuffix => " ambiguous"u8;

    public IReadOnlyList<CatFileObject> Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        List<CatFileObject> objects = [];
        foreach (var range in output.Split((byte)'\n'))
        {
            var line = output[range];
            if (line.IsEmpty)
            {
                continue;
            }

            var first = line.IndexOf((byte)' ');
            var last = line.LastIndexOf((byte)' ');
            if (line.EndsWith(MissingSuffix) || line.EndsWith(AmbiguousSuffix)
                || first < 0 || last <= first || !GitText.TryParseLong(line[(last + 1)..], out var size))
            {
                objects.Add(new CatFileObject(string.Empty, string.Empty, 0, true));
                continue;
            }

            objects.Add(new CatFileObject(GitText.Decode(line[..first]), GitText.Decode(line[(first + 1)..last]), size, false));
        }

        return objects;
    }
}
