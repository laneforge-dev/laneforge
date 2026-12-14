namespace Laneforge.Git.Repositories;

internal static class GitBlobReader
{
    private const int BinaryProbeBytes = 8 * 1024;

    private static readonly string[] BatchCheck = ["cat-file", "--batch-check", "-z"];

    public static async Task<GitFileContent?> ShowAsync(GitContext context, string revision, string path, GitShowOptions options, CancellationToken cancellationToken)
    {
        var objects = await CheckAsync(context, [ObjectName(revision, path)], cancellationToken);
        return await ReadAsync(context, objects.Count > 0 ? objects[0] : default, options, cancellationToken);
    }

    public static async Task<GitFilePair> ShowPairAsync(GitContext context, string baseRevision, string headRevision, string path, GitShowOptions options, CancellationToken cancellationToken)
    {
        var objects = await CheckAsync(context, [ObjectName(baseRevision, path), ObjectName(headRevision, path)], cancellationToken);
        var first = await ReadAsync(context, objects.Count > 0 ? objects[0] : default, options, cancellationToken);
        try
        {
            var second = await ReadAsync(context, objects.Count > 1 ? objects[1] : default, options, cancellationToken);
            return new GitFilePair(first, second);
        }
        catch
        {
            first?.Dispose();
            throw;
        }
    }

    private static string ObjectName(string revision, string path) => $"{revision}:{path.Replace('\\', '/')}";

    private static async Task<IReadOnlyList<CatFileObject>> CheckAsync(GitContext context, IReadOnlyList<string> names, CancellationToken cancellationToken)
    {
        using var input = GitInput.Names(context.Services.BufferPool, names);
        return await context.ParseAsync<CatFileBatchParser, IReadOnlyList<CatFileObject>>(
            GitInvocation.Of(GitCommand.CatFile, context.Path, BatchCheck).WithInput(input.Written),
            cancellationToken);
    }

    private static async Task<GitFileContent?> ReadAsync(GitContext context, CatFileObject item, GitShowOptions options, CancellationToken cancellationToken)
    {
        if (item.Missing || item.Oid.Length == 0 || !string.Equals(item.Type, "blob", StringComparison.Ordinal))
        {
            return null;
        }

        if (item.Size > options.MaxBytes)
        {
            return new GitFileContent(GitFileContentKind.TooLarge, item.Size, null);
        }

        var output = await context.ReadAsync(GitCommand.CatFile, ["cat-file", "blob", item.Oid], cancellationToken);
        var probe = output.Span[..Math.Min(output.Span.Length, BinaryProbeBytes)];
        if (probe.IndexOf((byte)0) >= 0)
        {
            output.Dispose();
            return new GitFileContent(GitFileContentKind.Binary, item.Size, null);
        }

        return new GitFileContent(GitFileContentKind.Text, item.Size, output.Buffer);
    }
}
