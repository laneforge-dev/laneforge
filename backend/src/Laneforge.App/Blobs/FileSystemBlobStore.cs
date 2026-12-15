using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using Laneforge.App.Abstraction.Blobs;
using Laneforge.Common.Abstraction.Memory;
using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.App.Blobs;

[SingletonService(typeof(IBlobStore))]
internal sealed class FileSystemBlobStore(ILaneforgeDirectories directories, IBufferPool pool, TimeProvider timeProvider) : IBlobStore
{
    public const string TemporaryFolder = ".tmp";
    public const int BufferBytes = 81920;

    private const int ShardLength = 2;

    public string Root => directories.Blobs;

    private string TemporaryRoot => Path.Combine(Root, TemporaryFolder);

    public async Task<BlobInfo> PutAsync(string key, Stream content, CancellationToken cancellationToken)
    {
        BlobKeys.EnsureValid(key);
        var target = PathOf(key);
        var temporary = Path.Combine(Directory.CreateDirectory(TemporaryRoot).FullName, $"{Guid.NewGuid():N}.tmp");
        try
        {
            var written = await WriteAsync(content, temporary, cancellationToken);
            if (!string.Equals(written, key, StringComparison.Ordinal))
            {
                throw new InvalidDataException($"Content does not match blob key {key}.");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            if (!TryMove(temporary, target))
            {
                Touch(target);
            }

            return Describe(key, new FileInfo(target));
        }
        finally
        {
            BlobFiles.TryDelete(temporary);
        }
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!BlobKeys.IsValid(key))
        {
            return Task.FromResult<Stream?>(null);
        }

        try
        {
            Stream stream = new FileStream(PathOf(key), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 1, FileOptions.Asynchronous);
            return Task.FromResult<Stream?>(stream);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return Task.FromResult<Stream?>(null);
        }
    }

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(BlobKeys.IsValid(key) && File.Exists(PathOf(key)));
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (BlobKeys.IsValid(key))
        {
            BlobFiles.TryDelete(PathOf(key));
        }

        return Task.CompletedTask;
    }

    public async IAsyncEnumerable<BlobInfo> ListAsync(string prefix, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        if (!BlobKeys.IsValidPrefix(prefix) || !Directory.Exists(Root))
        {
            yield break;
        }

        foreach (var shard in Shards(prefix))
        {
            var shardName = Path.GetFileName(shard);
            foreach (var file in new DirectoryInfo(shard).EnumerateFiles())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (BlobKeys.IsValid(file.Name)
                    && file.Name.StartsWith(prefix, StringComparison.Ordinal)
                    && file.Name.AsSpan(0, ShardLength).SequenceEqual(shardName))
                {
                    yield return Describe(file.Name, file);
                }
            }
        }
    }

    private List<string> Shards(string prefix)
    {
        if (prefix.Length >= ShardLength)
        {
            var shard = Path.Combine(Root, prefix[..ShardLength]);
            return Directory.Exists(shard) ? [shard] : [];
        }

        var shards = new List<string>();
        foreach (var directory in Directory.EnumerateDirectories(Root))
        {
            var name = Path.GetFileName(directory);
            if (name.Length == ShardLength && BlobKeys.IsValidPrefix(name) && name.StartsWith(prefix, StringComparison.Ordinal))
            {
                shards.Add(directory);
            }
        }

        return shards;
    }

    private string PathOf(string key) => Path.Combine(Root, key[..ShardLength], key);

    private async Task<string> WriteAsync(Stream content, string path, CancellationToken cancellationToken)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var buffer = pool.Rent<byte>(BufferBytes);
        var memory = buffer.GetMemory(BufferBytes);
        await using (var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.Asynchronous))
        {
            int read;
            while ((read = await content.ReadAsync(memory, cancellationToken)) > 0)
            {
                hash.AppendData(memory.Span[..read]);
                await target.WriteAsync(memory[..read], cancellationToken);
            }

            await target.FlushAsync(cancellationToken);
        }

        return BlobKeys.FromHash(hash);
    }

    private static bool TryMove(string source, string target)
    {
        if (File.Exists(target))
        {
            return false;
        }

        try
        {
            File.Move(source, target, false);
            return true;
        }
        catch (IOException) when (File.Exists(target))
        {
            return false;
        }
    }

    private void Touch(string path)
    {
        try
        {
            File.SetLastWriteTimeUtc(path, timeProvider.GetUtcNow().UtcDateTime);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static BlobInfo Describe(string key, FileInfo file) =>
        new(key, file.Length, new DateTimeOffset(file.LastWriteTimeUtc, TimeSpan.Zero));
}
