namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class CatFileContentParser : IGitParser<IReadOnlyList<CatFileContent>>
{
    public IReadOnlyList<CatFileContent> Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        List<CatFileContent> contents = [];
        var position = 0;
        while (position < output.Length)
        {
            var end = output[position..].IndexOf((byte)'\n');
            if (end < 0)
            {
                break;
            }

            var header = CatFileHeader.Parse(output.Slice(position, end));
            var start = position + end + 1;
            if (header.Missing)
            {
                contents.Add(new CatFileContent(header, start, true));
                position = start;
                continue;
            }

            var complete = start + header.Size <= output.Length;
            contents.Add(new CatFileContent(header, start, complete));
            if (!complete)
            {
                break;
            }

            position = (int)(start + header.Size + 1);
        }

        return contents;
    }
}
