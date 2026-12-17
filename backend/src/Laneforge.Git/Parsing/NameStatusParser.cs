namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class NameStatusParser : IGitParser<IReadOnlyList<GitFileChange>>
{
    public IReadOnlyList<GitFileChange> Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        List<GitFileChange> changes = [];
        ReadOnlySpan<byte> status = default;
        var expectPath = false;
        foreach (var range in output.Split((byte)0))
        {
            var field = output[range];
            if (!expectPath)
            {
                field = GitText.TrimLeadingNewlines(field);
                if (field.IsEmpty)
                {
                    continue;
                }

                status = field;
                expectPath = true;
                continue;
            }

            expectPath = false;
            changes.Add(new GitFileChange(GitText.Decode(field), GitChangeKinds.Of(status[0])));
        }

        return changes;
    }
}
