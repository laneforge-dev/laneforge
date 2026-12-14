namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class WordsParser : IGitParser<IReadOnlyList<string>>
{
    public IReadOnlyList<string> Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        List<string> words = [];
        var text = GitText.TrimLine(output);
        foreach (var range in text.SplitAny(" \n"u8))
        {
            var word = GitText.TrimLine(text[range]);
            if (!word.IsEmpty)
            {
                words.Add(GitText.Decode(word));
            }
        }

        return words;
    }
}
