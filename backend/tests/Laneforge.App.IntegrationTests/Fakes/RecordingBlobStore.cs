using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Laneforge.App.Abstraction.Blobs;
using Laneforge.App.Blobs;

namespace Laneforge.App.IntegrationTests.Fakes;

internal sealed class RecordingBlobStore : IBlobStore
{
    private readonly ConcurrentDictionary<string, byte[]> _blobs = new(StringComparer.Ordinal);
    private int _puts;

    public int PutCount => Volatile.Read(ref _puts);

    public bool FailPuts { get; set; }

    public IReadOnlyList<string> Keys => [.. _blobs.Keys];

    public async Task<BlobInfo> PutAsync(string key, Stream content, CancellationToken cancellationToken)
    {
        if (FailPuts)
        {
            throw new IOException("The disk is full.");
        }

        Interlocked.Increment(ref _puts);
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, cancellationToken);
        _blobs[key] = copy.ToArray();
        return new BlobInfo(key, copy.Length, DateTimeOffset.UnixEpoch);
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken) =>
        Task.FromResult<Stream?>(_blobs.TryGetValue(key, out var bytes) ? new MemoryStream(bytes, writable: false) : null);

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken) => Task.FromResult(_blobs.ContainsKey(key));

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        _blobs.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    public async IAsyncEnumerable<BlobInfo> ListAsync(string prefix, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        foreach (var pair in _blobs)
        {
            if (pair.Key.StartsWith(prefix, StringComparison.Ordinal))
            {
                yield return new BlobInfo(pair.Key, pair.Value.Length, DateTimeOffset.UnixEpoch);
            }
        }
    }
}
