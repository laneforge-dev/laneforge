using System.Text;
using Laneforge.App.Blobs;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Files;

namespace Laneforge.App.IntegrationTests.Blobs;

public sealed class FileSystemBlobStoreTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("laneforge-blobs-").FullName;
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero));
    private readonly CountingBufferPool _pool = new();
    private readonly FileSystemBlobStore _store;

    public FileSystemBlobStoreTests()
    {
        _store = new FileSystemBlobStore(new FakeLaneforgeDirectories(_root), _pool, _time);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => TestDirectory.Delete(_root);

    [Fact]
    public void Root_is_the_blobs_directory() =>
        _store.Root.Should().Be(Path.Combine(_root, "blobs"));

    [Fact]
    public async Task Put_stores_content_under_a_sharded_key_and_returns_its_buffer()
    {
        var key = BlobKeys.Compute("hello"u8);

        var info = await _store.PutAsync(key, Content("hello"), Token);

        info.Key.Should().Be(key);
        info.SizeBytes.Should().Be(5);
        (await File.ReadAllTextAsync(Path.Combine(_root, "blobs", key[..2], key), Token)).Should().Be("hello");
        BlobFilesOnDisk().Should().ContainSingle();
        _pool.TotalRented.Should().BeGreaterThan(0);
        _pool.HaveNoOutstandingRentals();
    }

    [Fact]
    public async Task Put_rejects_content_that_does_not_match_the_key_and_leaves_nothing()
    {
        var key = BlobKeys.Compute("hello"u8);

        var put = () => _store.PutAsync(key, Content("other"), Token);

        await put.Should().ThrowAsync<InvalidDataException>();
        (await _store.ExistsAsync(key, Token)).Should().BeFalse();
        Directory.EnumerateFiles(_store.Root, "*", SearchOption.AllDirectories).Should().BeEmpty();
        _pool.HaveNoOutstandingRentals();
    }

    [Theory]
    [InlineData("")]
    [InlineData("../escape")]
    [InlineData("ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789")]
    [InlineData("abc")]
    public async Task Put_rejects_an_invalid_key(string key)
    {
        var put = () => _store.PutAsync(key, Content("x"), Token);

        await put.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task Put_keeps_one_copy_and_refreshes_its_age_when_the_content_exists()
    {
        var key = BlobKeys.Compute("same"u8);
        await _store.PutAsync(key, Content("same"), Token);
        var path = Path.Combine(_store.Root, key[..2], key);
        File.SetLastWriteTimeUtc(path, _time.GetUtcNow().UtcDateTime.AddDays(-3));

        var info = await _store.PutAsync(key, Content("same"), Token);

        info.LastModified.Should().Be(_time.GetUtcNow());
        BlobFilesOnDisk().Should().ContainSingle();
    }

    [Fact]
    public async Task Put_succeeds_while_the_existing_blob_is_open_for_reading()
    {
        var key = BlobKeys.Compute("open"u8);
        await _store.PutAsync(key, Content("open"), Token);
        await using var reader = await _store.OpenReadAsync(key, Token);

        var info = await _store.PutAsync(key, Content("open"), Token);

        info.SizeBytes.Should().Be(4);
    }

    [Fact]
    public async Task Open_streams_the_content_and_returns_null_when_missing()
    {
        var key = BlobKeys.Compute("stream"u8);
        await _store.PutAsync(key, Content("stream"), Token);

        await using var stream = await _store.OpenReadAsync(key, Token);
        using var reader = new StreamReader(stream!);

        (await reader.ReadToEndAsync(Token)).Should().Be("stream");
        (await _store.OpenReadAsync(BlobKeys.Compute("missing"u8), Token)).Should().BeNull();
        (await _store.OpenReadAsync("../escape", Token)).Should().BeNull();
    }

    [Fact]
    public async Task Delete_removes_a_blob_that_is_open_for_reading()
    {
        var key = BlobKeys.Compute("busy"u8);
        await _store.PutAsync(key, Content("busy"), Token);
        var reader = await _store.OpenReadAsync(key, Token);

        await _store.DeleteAsync(key, Token);
        await reader!.DisposeAsync();

        (await _store.ExistsAsync(key, Token)).Should().BeFalse();
    }

    [Fact]
    public async Task Delete_ignores_a_missing_blob()
    {
        var delete = () => _store.DeleteAsync(BlobKeys.Compute("gone"u8), Token);

        await delete.Should().NotThrowAsync();
    }

    [Fact]
    public async Task List_returns_blobs_matching_the_prefix()
    {
        List<string> keys = [];
        for (var index = 0; index < 40; index++)
        {
            var content = $"blob-{index}";
            var key = BlobKeys.Compute(Encoding.UTF8.GetBytes(content));
            await _store.PutAsync(key, Content(content), Token);
            keys.Add(key);
        }

        var prefix = keys[0][..1];

        var all = await _store.ListAsync("", Token).ToListAsync(Token);
        var matching = await _store.ListAsync(prefix, Token).ToListAsync(Token);
        var exact = await _store.ListAsync(keys[1], Token).ToListAsync(Token);
        var invalid = await _store.ListAsync("XY", Token).ToListAsync(Token);

        all.Select(blob => blob.Key).Should().BeEquivalentTo(keys);
        matching.Select(blob => blob.Key).Should().BeEquivalentTo(keys.Where(key => key.StartsWith(prefix, StringComparison.Ordinal)));
        exact.Should().ContainSingle(blob => blob.Key == keys[1]);
        invalid.Should().BeEmpty();
    }

    [Fact]
    public async Task List_skips_foreign_files_and_temporary_uploads()
    {
        var key = BlobKeys.Compute("real"u8);
        await _store.PutAsync(key, Content("real"), Token);
        await File.WriteAllTextAsync(Path.Combine(_store.Root, key[..2], "notes.txt"), "x", Token);
        Directory.CreateDirectory(Path.Combine(_store.Root, FileSystemBlobStore.TemporaryFolder));
        await File.WriteAllTextAsync(Path.Combine(_store.Root, FileSystemBlobStore.TemporaryFolder, "upload.tmp"), "x", Token);

        var all = await _store.ListAsync("", Token).ToListAsync(Token);

        all.Should().ContainSingle(blob => blob.Key == key);
    }

    [Fact]
    public async Task List_of_a_missing_root_is_empty() =>
        (await new FileSystemBlobStore(new FakeLaneforgeDirectories(Path.Combine(_root, "none")), _pool, _time).ListAsync("", Token).ToListAsync(Token)).Should().BeEmpty();

    private IEnumerable<string> BlobFilesOnDisk() =>
        Directory.EnumerateFiles(_store.Root, "*", SearchOption.AllDirectories)
            .Where(path => !path.Contains(FileSystemBlobStore.TemporaryFolder, StringComparison.Ordinal));

    private static MemoryStream Content(string text) => new(Encoding.UTF8.GetBytes(text));
}
