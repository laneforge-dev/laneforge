using System.Text;
using Laneforge.Core.Blobs;
using Laneforge.Core.Store.Options;
using Laneforge.Core.Store.Sqlite;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using SQLite.Framework;

namespace Laneforge.Core.UnitTests.Tests.Blobs;

public sealed class BlobSweeperTests : StoreTestingBase
{
    private readonly FakeTimeProvider _time = new(DateTimeOffset.UtcNow);
    private readonly FileSystemBlobStore _blobs;
    private readonly BlobSweeper _sweeper;

    public BlobSweeperTests()
    {
        CreateDatabase().Dispose();
        _blobs = new FileSystemBlobStore(Options.Create(new StoreOptions { DatabasePath = TestDatabase.DatabasePath }), _time);
        _sweeper = new BlobSweeper(_blobs, new BlobReferences(TestDatabase.Pool), _time);
    }

    private static CancellationToken Token => CurrentCancellationToken;

    [Fact]
    public async Task SweepAsync_Should_DeleteOnlyOldUnreferencedBlobs()
    {
        var session = await AddSessionAsync();
        var attached = await PutAsync("attached", TimeSpan.FromHours(5));
        var media = await PutAsync("media", TimeSpan.FromHours(5));
        var orphan = await PutAsync("orphan", TimeSpan.FromHours(5));
        var young = await PutAsync("young", TimeSpan.FromMinutes(10));
        await InsertAttachmentAsync(attached);
        await InsertMediaAsync(session.Id, media);

        var deleted = await _sweeper.SweepAsync(Token);

        deleted.Should().Be(1);
        (await _blobs.ExistsAsync(orphan, Token)).Should().BeFalse();
        (await _blobs.ExistsAsync(attached, Token)).Should().BeTrue();
        (await _blobs.ExistsAsync(media, Token)).Should().BeTrue();
        (await _blobs.ExistsAsync(young, Token)).Should().BeTrue();
    }

    [Fact]
    public async Task SweepAsync_Should_DeleteMediaBlob_When_SessionIsGone()
    {
        var session = await AddSessionAsync();
        var media = await PutAsync("media", TimeSpan.FromHours(2));
        await InsertMediaAsync(session.Id, media);
        await SaveAsync(database => database.AgentSessions.Remove(session));

        await _sweeper.SweepAsync(Token);

        (await _blobs.ExistsAsync(media, Token)).Should().BeFalse();
    }

    private async Task<string> PutAsync(string content, TimeSpan age)
    {
        var key = BlobKeys.Compute(Encoding.UTF8.GetBytes(content));
        await _blobs.PutAsync(key, new MemoryStream(Encoding.UTF8.GetBytes(content)), Token);
        File.SetLastWriteTimeUtc(Path.Combine(_blobs.Root, key[..2], key), (_time.GetUtcNow() - age).UtcDateTime);
        return key;
    }

    private Task InsertAttachmentAsync(string key) =>
        ExecuteAsync(
            """
            INSERT INTO attachments (id, session_id, blob_key, name, media_type, size_bytes, created_at)
            VALUES (@id, NULL, @blob_key, 'a.txt', 'text/plain', 1, @now);
            """,
            new SQLiteParameter { Name = "@id", Value = SqliteValues.FromGuid(Guid.NewGuid()) },
            new SQLiteParameter { Name = "@blob_key", Value = key },
            new SQLiteParameter { Name = "@now", Value = SqliteValues.FromTimestamp(_time.GetUtcNow()) });

    private Task InsertMediaAsync(Guid sessionId, string key) =>
        ExecuteAsync(
            """
            INSERT INTO session_media (id, session_id, kind, sources, name, media_type, blob_key, event_sequence, created_at, updated_at)
            VALUES (@id, @session_id, 'Image', 1, 'shot.png', 'image/png', @blob_key, 1, @now, @now);
            """,
            new SQLiteParameter { Name = "@id", Value = SqliteValues.FromGuid(Guid.NewGuid()) },
            new SQLiteParameter { Name = "@session_id", Value = SqliteValues.FromGuid(sessionId) },
            new SQLiteParameter { Name = "@blob_key", Value = key },
            new SQLiteParameter { Name = "@now", Value = SqliteValues.FromTimestamp(_time.GetUtcNow()) });

    private async Task ExecuteAsync(string sql, params SQLiteParameter[] parameters)
    {
        using var database = CreateDatabase();
        await Task.Run(() => database.Connection.Execute(sql, parameters), Token);
    }
}
