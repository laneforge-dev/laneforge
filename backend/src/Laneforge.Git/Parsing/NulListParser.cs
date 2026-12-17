namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class NulListParser : IGitParser<IReadOnlyList<string>>
{
    public IReadOnlyList<string> Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        List<string> items = [];
        foreach (var range in output.Split((byte)0))
        {
            var item = GitText.TrimLine(output[range]);
            if (!item.IsEmpty)
            {
                items.Add(GitText.Decode(item));
            }
        }

        return items;
    }
}
