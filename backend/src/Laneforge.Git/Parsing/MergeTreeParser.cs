namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class MergeTreeParser : IGitParser<GitMergePreflight>
{
    public GitMergePreflight Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        string? tree = null;
        List<string> conflicted = [];
        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (var range in output.Split((byte)0))
        {
            var field = GitText.TrimLine(output[range]);
            if (field.IsEmpty)
            {
                continue;
            }

            if (tree is null)
            {
                tree = GitText.Decode(field);
                continue;
            }

            if (context.ExitCode == 1)
            {
                var path = GitText.Decode(field);
                if (seen.Add(path))
                {
                    conflicted.Add(path);
                }
            }
        }

        return new GitMergePreflight(context.ExitCode == 0, tree, conflicted);
    }
}
