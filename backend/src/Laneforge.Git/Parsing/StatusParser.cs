namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class StatusParser : IGitParser<StatusParseResult>
{
    public StatusParseResult Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        var header = new StatusHeader();
        List<GitFileChange> files = [];
        List<string> conflicted = [];
        List<string> untracked = [];
        List<string> untrackedDirectories = [];
        var skipNext = false;
        foreach (var range in output.Split((byte)0))
        {
            var entry = GitText.TrimLeadingNewlines(output[range]);
            if (skipNext)
            {
                skipNext = false;
                continue;
            }

            if (entry.IsEmpty)
            {
                continue;
            }

            switch (entry[0])
            {
                case (byte)'#':
                    header.Accept(entry);
                    break;
                case (byte)'1' when entry.Length > 3:
                    if (AfterFields(entry, 8) is { } ordinaryPath)
                    {
                        files.Add(new GitFileChange(GitText.Decode(entry[ordinaryPath..]), KindOf(entry[2], entry[3])));
                    }

                    break;
                case (byte)'2' when entry.Length > 3:
                    if (AfterFields(entry, 9) is { } renamedPath)
                    {
                        files.Add(new GitFileChange(GitText.Decode(entry[renamedPath..]), KindOf(entry[2], entry[3])));
                    }

                    skipNext = true;
                    break;
                case (byte)'u':
                    if (AfterFields(entry, 10) is { } unmergedPath)
                    {
                        var path = GitText.Decode(entry[unmergedPath..]);
                        conflicted.Add(path);
                        files.Add(new GitFileChange(path, GitChangeKind.Modified));
                    }

                    break;
                case (byte)'?' when entry.Length > 2:
                    var untrackedPath = GitText.Decode(entry[2..]);
                    if (untrackedPath.EndsWith('/'))
                    {
                        untrackedDirectories.Add(untrackedPath);
                    }

                    untracked.Add(untrackedPath);
                    files.Add(new GitFileChange(untrackedPath, GitChangeKind.Added));
                    break;
            }
        }

        return new StatusParseResult(header.Branch, header.Head, header.ToUpstream(), files, conflicted, untracked, untrackedDirectories);
    }

    private static int? AfterFields(ReadOnlySpan<byte> entry, int fields)
    {
        var offset = 0;
        for (var index = 0; index < fields; index++)
        {
            var space = entry[offset..].IndexOf((byte)' ');
            if (space < 0)
            {
                return null;
            }

            offset += space + 1;
        }

        return offset < entry.Length ? offset : null;
    }

    private static GitChangeKind KindOf(byte index, byte worktree)
    {
        if (index == (byte)'D' || worktree == (byte)'D')
        {
            return GitChangeKind.Deleted;
        }

        return index == (byte)'A' ? GitChangeKind.Added : GitChangeKind.Modified;
    }
}
