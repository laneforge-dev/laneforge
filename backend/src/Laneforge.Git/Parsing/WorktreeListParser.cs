namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class WorktreeListParser(IPathRules pathRules) : IGitParser<IReadOnlyList<GitWorktree>>
{
    private static ReadOnlySpan<byte> HeadsPrefix => "refs/heads/"u8;

    public IReadOnlyList<GitWorktree> Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        List<GitWorktree> worktrees = [];
        var block = new WorktreeBlock();
        foreach (var range in output.Split((byte)0))
        {
            var field = GitText.TrimLeadingNewlines(output[range]);
            if (field.IsEmpty)
            {
                block.FlushTo(worktrees);
                continue;
            }

            var space = field.IndexOf((byte)' ');
            var key = space < 0 ? field : field[..space];
            var value = space < 0 ? ReadOnlySpan<byte>.Empty : field[(space + 1)..];
            if (key.SequenceEqual("worktree"u8))
            {
                block.FlushTo(worktrees);
                block.Path = pathRules.Normalize(GitText.Decode(value));
            }
            else if (key.SequenceEqual("HEAD"u8))
            {
                block.Head = GitText.Decode(value);
            }
            else if (key.SequenceEqual("branch"u8))
            {
                block.Branch = GitText.Decode(value.StartsWith(HeadsPrefix) ? value[HeadsPrefix.Length..] : value);
            }
            else if (key.SequenceEqual("bare"u8))
            {
                block.Bare = true;
            }
            else if (key.SequenceEqual("locked"u8))
            {
                block.Locked = true;
                block.LockReason = value.IsEmpty ? null : GitText.Decode(value);
            }
            else if (key.SequenceEqual("prunable"u8))
            {
                block.Prunable = true;
            }
        }

        block.FlushTo(worktrees);
        return worktrees;
    }
}
