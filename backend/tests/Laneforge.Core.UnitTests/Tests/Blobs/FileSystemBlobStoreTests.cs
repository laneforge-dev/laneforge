using System.Text;
using Laneforge.Core.Blobs;
using Laneforge.Core.Store.Options;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Laneforge.Core.UnitTests.Tests.Blobs;

public sealed class FileSystemBlobStoreTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("laneforge-blobs-").FullName;
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero));
    private readonly FileSystemBlobStore _store;

    public FileSystemBlobStoreTests()
    {
        _store = CreateStore();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public void Root_Should_LieNextToTheDatabase()
    {
        _store.Root.Should().Be(Path.Combine(_root, "blobs"));
    }

    [Fact]
    public async Task PutAsync_Should_StoreContentUnderShardedKey()
    {
        var key = BlobKeys.Compute("hello"u8.ToArray());

        var info = await _store.PutAsync(key, Content("hello"), Token);

        info.Key.Should().Be(key);
        info.SizeBytes.Should().Be(5);
        File.ReadAllText(Path.Combine(_root, "blobs", key[..2], key)).Should().Be("hello");
        Directory.EnumerateFiles(_store.Root, "*", SearchOption.AllDirectories).Should().ContainSingle();
    }

    [Fact]
    public async Task PutAsync_Should_RejectAndLeaveNothing_When_ContentDoesNotMatchKey()
    {
        var key = BlobKeys.Compute("hello"u8.ToArray());

        var put = () => _store.PutAsync(key, Content("other"), Token);

        await put.Should().ThrowAsync<InvalidDataException>();
        (await _store.ExistsAsync(key, Token)).Should().BeFalse();
        Directory.EnumerateFiles(_store.Root, "*", SearchOption.AllDirectories).Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("../escape")]
    [InlineData("ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789")]
    [InlineData("abc")]
    public async Task PutAsync_Should_RejectInvalidKey(string key)
    {
        var put = () => _store.PutAsync(key, Content("x"), Token);

        await put.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task PutAsync_Should_KeepOneCopyAndRefreshAge_When_ContentAlreadyExists()
    {
        var key = BlobKeys.Compute("same"u8.ToArray());
        await _store.PutAsync(key, Content("same"), Token);
        var path = Path.Combine(_store.Root, key[..2], key);
        File.SetLastWriteTimeUtc(path, _time.GetUtcNow().UtcDateTime.AddDays(-3));

        var info = await _store.PutAsync(key, Content("same"), Token);

        info.LastModified.Should().BeAfter(_time.GetUtcNow().AddDays(-1));
        Directory.EnumerateFiles(_store.Root, "*", SearchOption.AllDirectories).Should().ContainSingle();
    }

    [Fact]
    public async Task PutAsync_Should_Succeed_When_ExistingBlobIsOpenForReading()
    {
        var key = BlobKeys.Compute("open"u8.ToArray());
        await _store.PutAsync(key, Content("open"), Token);
        await using var reader = await _store.OpenReadAsync(key, Token);

        var info = await _store.PutAsync(key, Content("open"), Token);

        info.SizeBytes.Should().Be(4);
    }

    [Fact]
    public async Task OpenReadAsync_Should_StreamContent_And_ReturnNull_When_Missing()
    {
        var key = BlobKeys.Compute("stream"u8.ToArray());
        await _store.PutAsync(key, Content("stream"), Token);

        await using var stream = await _store.OpenReadAsync(key, Token);
        using var reader = new StreamReader(stream!);

        (await reader.ReadToEndAsync(Token)).Should().Be("stream");
        (await _store.OpenReadAsync(BlobKeys.Compute("missing"u8.ToArray()), Token)).Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_Should_RemoveBlob_When_ItIsOpenForReading()
    {
        var key = BlobKeys.Compute("busy"u8.ToArray());
        await _store.PutAsync(key, Content("busy"), Token);
        var reader = await _store.OpenReadAsync(key, Token);

        await _store.DeleteAsync(key, Token);
        await reader!.DisposeAsync();

        (await _store.ExistsAsync(key, Token)).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_Should_IgnoreMissingBlob()
    {
        var delete = () => _store.DeleteAsync(BlobKeys.Compute("gone"u8.ToArray()), Token);

        await delete.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ListAsync_Should_ReturnBlobsMatchingPrefix()
    {
        string[] keys = [.. await Task.WhenAll(Enumerable.Range(0, 40).Select(async index =>
        {
            var content = $"blob-{index}";
            var key = BlobKeys.Compute(Encoding.UTF8.GetBytes(content));
            await _store.PutAsync(key, Content(content), Token);
            return key;
        }))];
        var prefix = keys[0][..1];

        var all = await _store.ListAsync("", Token).ToListAsync(Token);
        var matching = await _store.ListAsync(prefix, Token).ToListAsync(Token);
        var exact = await _store.ListAsync(keys[1], Token).ToListAsync(Token);

        all.Select(blob => blob.Key).Should().BeEquivalentTo(keys);
        matching.Select(blob => blob.Key).Should().BeEquivalentTo(keys.Where(key => key.StartsWith(prefix, StringComparison.Ordinal)));
        exact.Should().ContainSingle(blob => blob.Key == keys[1]);
    }

    [Fact]
    public async Task ListAsync_Should_SkipForeignFiles()
    {
        var key = BlobKeys.Compute("real"u8.ToArray());
        await _store.PutAsync(key, Content("real"), Token);
        File.WriteAllText(Path.Combine(_store.Root, key[..2], "notes.txt"), "x");

        var all = await _store.ListAsync("", Token).ToListAsync(Token);

        all.Should().ContainSingle(blob => blob.Key == key);
    }

    [Fact]
    public void Constructor_Should_RemoveStaleTemporaryFiles()
    {
        var temporary = Directory.CreateDirectory(Path.Combine(_store.Root, ".tmp")).FullName;
        var stale = Path.Combine(temporary, "stale.tmp");
        var fresh = Path.Combine(temporary, "fresh.tmp");
        File.WriteAllText(stale, "x");
        File.WriteAllText(fresh, "x");
        File.SetLastWriteTimeUtc(stale, _time.GetUtcNow().UtcDateTime.AddHours(-2));

        CreateStore();

        File.Exists(stale).Should().BeFalse();
        File.Exists(fresh).Should().BeTrue();
    }

    private FileSystemBlobStore CreateStore() =>
        new(Options.Create(new StoreOptions { DatabasePath = Path.Combine(_root, "laneforge.db") }), _time);

    private static MemoryStream Content(string text) => new(Encoding.UTF8.GetBytes(text));
}
