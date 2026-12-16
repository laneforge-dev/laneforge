using System.Text;

namespace Laneforge.Git.Repositories;

internal static class GitBlobReader
{
    private const int BinaryProbeBytes = 8 * 1024;
    private const int HeaderBytes = 256;

    private static readonly string[] Batch = ["cat-file", "--batch", "-z"];

    public static async Task<GitFileContent?> ShowAsync(GitContext context, string revision, string path, GitShowOptions options, CancellationToken cancellationToken)
    {
        var contents = await ReadAsync(context, [ObjectName(revision, path)], options, cancellationToken);
        return contents[0];
    }

    public static async Task<GitFilePair> ShowPairAsync(GitContext context, string baseRevision, string headRevision, string path, GitShowOptions options, CancellationToken cancellationToken)
    {
        var contents = await ReadAsync(context, [ObjectName(baseRevision, path), ObjectName(headRevision, path)], options, cancellationToken);
        return new GitFilePair(contents[0], contents[1]);
    }

    private static string ObjectName(string revision, string path) => $"{revision}:{path.Replace('\\', '/')}";

    private static async Task<GitFileContent?[]> ReadAsync(GitContext context, string[] names, GitShowOptions options, CancellationToken cancellationToken)
    {
        var contents = new GitFileContent?[names.Length];
        try
        {
            for (var next = 0; next < names.Length;)
            {
                next = await ReadBatchAsync(context, names, next, contents, options, cancellationToken);
            }

            return contents;
        }
        catch
        {
            foreach (var content in contents)
            {
                content?.Dispose();
            }

            throw;
        }
    }

    private static async Task<int> ReadBatchAsync(GitContext context, string[] names, int first, GitFileContent?[] contents, GitShowOptions options, CancellationToken cancellationToken)
    {
        var pending = names[first..];
        using var input = GitInput.Names(context.Services.BufferPool, pending);
        var invocation = GitInvocation.Of(GitCommand.CatFile, context.Path, Batch)
            .WithInput(input.Written)
            .Limiting(OutputLimit(pending, options));
        using var output = await context.RunAsync(invocation, null, null, cancellationToken);
        var entries = context.Parse<CatFileContentParser, IReadOnlyList<CatFileContent>>(GitCommand.CatFile, output);
        var index = first;
        foreach (var entry in entries)
        {
            if (index == names.Length || (!entry.Complete && entry.Object.Size <= options.MaxBytes))
            {
                break;
            }

            contents[index++] = Content(context, entry, output.Span, options);
        }

        return index > first
            ? index
            : throw new FormatException("git cat-file --batch returned no object.");
    }

    private static long OutputLimit(string[] names, GitShowOptions options)
    {
        var limit = 0L;
        foreach (var name in names)
        {
            limit += options.MaxBytes + Encoding.UTF8.GetByteCount(name) + HeaderBytes;
        }

        return limit;
    }

    private static GitFileContent? Content(GitContext context, CatFileContent entry, ReadOnlySpan<byte> output, GitShowOptions options)
    {
        var item = entry.Object;
        if (item.Missing || item.Oid.Length == 0 || !string.Equals(item.Type, "blob", StringComparison.Ordinal))
        {
            return null;
        }

        if (item.Size > options.MaxBytes)
        {
            return new GitFileContent(GitFileContentKind.TooLarge, item.Size, null);
        }

        var blob = output.Slice(entry.Start, (int)item.Size);
        if (blob[..Math.Min(blob.Length, BinaryProbeBytes)].IndexOf((byte)0) >= 0)
        {
            return new GitFileContent(GitFileContentKind.Binary, item.Size, null);
        }

        return new GitFileContent(GitFileContentKind.Text, item.Size, context.Services.BufferPool.Copy(blob));
    }
}
