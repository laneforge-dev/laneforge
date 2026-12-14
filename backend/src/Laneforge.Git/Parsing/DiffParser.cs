namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class DiffParser : IGitParser<IReadOnlyList<DiffFile>>
{
    private static ReadOnlySpan<byte> FileHeader => "diff --git "u8;

    private static ReadOnlySpan<byte> HunkHeader => "@@ -"u8;

    private static ReadOnlySpan<byte> NewFile => "new file mode"u8;

    private static ReadOnlySpan<byte> DeletedFile => "deleted file mode"u8;

    private static ReadOnlySpan<byte> BinaryFiles => "Binary files "u8;

    public IReadOnlyList<DiffFile> Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        var builder = new DiffFileBuilder();
        foreach (var range in output.Split((byte)'\n'))
        {
            var line = output[range];
            if (!line.IsEmpty && line[^1] == (byte)'\r')
            {
                line = line[..^1];
            }

            Accept(line, builder);
        }

        return builder.Complete();
    }

    public void Accept(ReadOnlySpan<byte> line, DiffFileBuilder builder)
    {
        if (line.StartsWith(FileHeader))
        {
            builder.Start(DiffPathDecoder.Decode(line[FileHeader.Length..]));
            return;
        }

        if (!builder.HasFile || line.IsEmpty)
        {
            return;
        }

        if (line.StartsWith(HunkHeader))
        {
            AcceptHunk(line[HunkHeader.Length..], builder);
        }
        else if (line.StartsWith(NewFile))
        {
            builder.Kind(GitChangeKind.Added);
        }
        else if (line.StartsWith(DeletedFile))
        {
            builder.Kind(GitChangeKind.Deleted);
        }
        else if (line.StartsWith(BinaryFiles))
        {
            builder.Binary();
        }
    }

    private static void AcceptHunk(ReadOnlySpan<byte> spec, DiffFileBuilder builder)
    {
        var space = spec.IndexOf((byte)' ');
        if (space < 0 || !TryRange(spec[..space], out var oldStart, out var oldCount))
        {
            return;
        }

        var rest = spec[(space + 1)..];
        var newEnd = rest.IndexOf((byte)' ');
        if (newEnd < 1 || rest[0] != (byte)'+' || !TryRange(rest[1..newEnd], out _, out var newCount))
        {
            return;
        }

        builder.Hunk(
            oldCount == 0
                ? new GitLineRange(Math.Max(oldStart, 1), Math.Max(oldStart, 1), true)
                : new GitLineRange(oldStart, oldStart + oldCount - 1, false),
            newCount,
            oldCount);
    }

    private static bool TryRange(ReadOnlySpan<byte> text, out int start, out int count)
    {
        var comma = text.IndexOf((byte)',');
        count = 1;
        return comma < 0
            ? GitText.TryParseInt(text, out start)
            : GitText.TryParseInt(text[..comma], out start) && GitText.TryParseInt(text[(comma + 1)..], out count);
    }
}
