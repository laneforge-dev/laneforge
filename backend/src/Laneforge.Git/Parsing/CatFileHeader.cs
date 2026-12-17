namespace Laneforge.Git.Parsing;

internal static class CatFileHeader
{
    private static ReadOnlySpan<byte> MissingSuffix => " missing"u8;

    private static ReadOnlySpan<byte> AmbiguousSuffix => " ambiguous"u8;

    public static CatFileObject Parse(ReadOnlySpan<byte> line)
    {
        var first = line.IndexOf((byte)' ');
        var last = line.LastIndexOf((byte)' ');
        if (line.EndsWith(MissingSuffix) || line.EndsWith(AmbiguousSuffix)
            || first < 0 || last <= first || !GitText.TryParseLong(line[(last + 1)..], out var size))
        {
            return new CatFileObject(string.Empty, string.Empty, 0, true);
        }

        return new CatFileObject(GitText.Decode(line[..first]), GitText.Decode(line[(first + 1)..last]), size, false);
    }
}
