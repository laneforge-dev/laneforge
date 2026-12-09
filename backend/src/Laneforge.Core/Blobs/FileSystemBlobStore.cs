using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using Laneforge.Core.Abstraction.Blobs;
using Laneforge.Core.Blobs.Models;
using Laneforge.Core.Store.Options;

namespace Laneforge.Core.Blobs;

[SingletonService(typeof(IBlobStore))]
internal sealed class FileSystemBlobStore : IBlobStore
{
    private const string TemporaryFolder = ".tmp";
    private const int BufferBytes = 81920;
    private const int ShardLength = 2;

    private static readonly TimeSpan TemporaryRetention = TimeSpan.FromHours(1);

    private readonly TimeProvider _timeProvider;

    public FileSystemBlobStore(IOptions<StoreOptions> storeOptions, TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        Root = Path.Combine(
            Path.GetDirectoryName(Path.GetFullPath(storeOptions.Value.DatabasePath)) ?? Path.GetTempPath(),
            "blobs");
        RemoveStaleTemporaryFiles();
    }

    public string Root { get; }

    private string TemporaryRoot => Path.Combine(Root, TemporaryFolder);

    public async Task<BlobInfo> PutAsync(string key, Stream content, CancellationToken cancellationToken)
    {
        BlobKeys.EnsureValid(key);
        var target = PathOf(key);
        var temporary = Path.Combine(Directory.CreateDirectory(TemporaryRoot).FullName, $"{Guid.NewGuid():N}.tmp");
        try
        {
            var hash = await WriteAsync(content, temporary, cancellationToken);
            if (!string.Equals(BlobKeys.FromHash(hash), key, StringComparison.Ordinal))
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
            TryDeleteFile(temporary);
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
            Stream stream = new FileStream(
                PathOf(key),
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read | FileShare.Delete,
                BufferBytes,
                true);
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
            TryDeleteFile(PathOf(key));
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
            foreach (var file in new DirectoryInfo(shard).EnumerateFiles())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (BlobKeys.IsValid(file.Name)
                    && file.Name.StartsWith(prefix, StringComparison.Ordinal)
                    && string.Equals(file.Name[..ShardLength], Path.GetFileName(shard), StringComparison.Ordinal))
                {
                    yield return Describe(file.Name, file);
                }
            }
        }
    }

    private IEnumerable<string> Shards(string prefix)
    {
        if (prefix.Length >= ShardLength)
        {
            var shard = Path.Combine(Root, prefix[..ShardLength]);
            return Directory.Exists(shard) ? [shard] : [];
        }

        return Directory.EnumerateDirectories(Root)
            .Where(directory => Path.GetFileName(directory) is { Length: ShardLength } name
                                && name.All(char.IsAsciiHexDigitLower)
                                && name.StartsWith(prefix, StringComparison.Ordinal));
    }

    private string PathOf(string key) => Path.Combine(Root, key[..ShardLength], key);

    private static async Task<byte[]> WriteAsync(Stream content, string path, CancellationToken cancellationToken)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using (var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferBytes, true))
        {
            var buffer = new byte[BufferBytes];
            int read;
            while ((read = await content.ReadAsync(buffer, cancellationToken)) > 0)
            {
                hash.AppendData(buffer, 0, read);
                await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }

            await target.FlushAsync(cancellationToken);
        }

        return hash.GetHashAndReset();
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
            File.SetLastWriteTimeUtc(path, _timeProvider.GetUtcNow().UtcDateTime);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private void RemoveStaleTemporaryFiles()
    {
        if (!Directory.Exists(TemporaryRoot))
        {
            return;
        }

        var cutoff = _timeProvider.GetUtcNow().UtcDateTime - TemporaryRetention;
        foreach (var file in new DirectoryInfo(TemporaryRoot).EnumerateFiles())
        {
            if (file.LastWriteTimeUtc < cutoff)
            {
                TryDeleteFile(file.FullName);
            }
        }
    }

    private static BlobInfo Describe(string key, FileInfo file) =>
        new(key, file.Length, new DateTimeOffset(file.LastWriteTimeUtc, TimeSpan.Zero));

    private static void TryDeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}
