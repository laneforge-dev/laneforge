namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class CatFileBatchParser : IGitParser<IReadOnlyList<CatFileObject>>
{
    public IReadOnlyList<CatFileObject> Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        List<CatFileObject> objects = [];
        foreach (var range in output.Split((byte)'\n'))
        {
            var line = output[range];
            if (!line.IsEmpty)
            {
                objects.Add(CatFileHeader.Parse(line));
            }
        }

        return objects;
    }
}
