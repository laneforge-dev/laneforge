namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class GitDirectoriesParser(IPathRules pathRules) : IGitParser<GitDirectoryInfo>
{
    public GitDirectoryInfo Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        var lines = new string?[4];
        var count = 0;
        foreach (var range in output.Split((byte)'\n'))
        {
            var line = GitText.TrimLine(output[range]);
            if (line.IsEmpty || count >= lines.Length)
            {
                continue;
            }

            lines[count++] = GitText.Decode(line);
        }

        if (lines[0] is not { } gitDirectory)
        {
            throw new FormatException("rev-parse returned no git directory.");
        }

        var normalized = pathRules.Normalize(gitDirectory);
        var commonDirectory = pathRules.Normalize(lines[1] ?? gitDirectory);
        var isBare = string.Equals(lines[2], "true", StringComparison.Ordinal);
        string? worktreeRoot = count > 3 && lines[3] is { } top ? pathRules.Normalize(top) : null;
        return new GitDirectoryInfo(normalized, commonDirectory, worktreeRoot, isBare);
    }
}
