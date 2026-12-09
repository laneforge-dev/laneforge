using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Laneforge.Core.Abstraction.Blobs;
using Laneforge.Core.Blobs.Models;

namespace Laneforge.Core.UnitTests.Fakes;

internal sealed class RecordingBlobStore : IBlobStore
{
    private readonly ConcurrentDictionary<string, byte[]> _blobs = new(StringComparer.Ordinal);

    public int PutCount { get; private set; }

    public IReadOnlyCollection<string> Keys => [.. _blobs.Keys];

    public async Task<BlobInfo> PutAsync(string key, Stream content, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        _blobs[key] = buffer.ToArray();
        PutCount++;
        return new BlobInfo(key, buffer.Length, DateTimeOffset.UtcNow);
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken) =>
        Task.FromResult<Stream?>(_blobs.TryGetValue(key, out var content) ? new MemoryStream(content, writable: false) : null);

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken) => Task.FromResult(_blobs.ContainsKey(key));

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        _blobs.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    public async IAsyncEnumerable<BlobInfo> ListAsync(string prefix, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var (key, content) in _blobs.Where(entry => entry.Key.StartsWith(prefix, StringComparison.Ordinal)))
        {
            yield return new BlobInfo(key, content.LongLength, DateTimeOffset.UtcNow);
        }

        await Task.CompletedTask;
    }
}
