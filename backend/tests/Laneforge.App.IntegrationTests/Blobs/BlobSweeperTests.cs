using System.Text;
using Laneforge.App.Abstraction.Blobs;
using Laneforge.App.Attachments.Models;
using Laneforge.App.Blobs;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Media.Models;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Contracts.Media.Models;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Blobs;

public sealed class BlobSweeperTests : IAsyncLifetime
{
    private readonly AppHarness _harness = AppHarness.Create().WithoutAttachmentSweepJob().Build();

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private IBlobStore Blobs => _harness.Services.GetRequiredService<IBlobStore>();

    private string BlobRoot => _harness.Services.GetRequiredService<ILaneforgeDirectories>().Blobs;

    [Fact]
    public async Task Sweep_deletes_only_old_unreferenced_blobs()
    {
        var session = await _harness.AddSessionAsync();
        var attached = await PutAsync("attached", TimeSpan.FromHours(5));
        var media = await PutAsync("media", TimeSpan.FromHours(5));
        var orphan = await PutAsync("orphan", TimeSpan.FromHours(5));
        var young = await PutAsync("young", TimeSpan.FromMinutes(10));
        await _harness.CommitAsync(work =>
        {
            work.Store.Attachments.Add(Attachment(attached));
            work.Store.SessionMedia.Add(Media(session.Id, media));
        });

        var deleted = await SweepAsync();

        deleted.Should().Be(1);
        (await Blobs.ExistsAsync(orphan, Token)).Should().BeFalse();
        (await Blobs.ExistsAsync(attached, Token)).Should().BeTrue();
        (await Blobs.ExistsAsync(media, Token)).Should().BeTrue();
        (await Blobs.ExistsAsync(young, Token)).Should().BeTrue();
    }

    [Fact]
    public async Task Sweep_deletes_the_media_blob_of_a_removed_session()
    {
        var session = await _harness.AddSessionAsync();
        var media = await PutAsync("media", TimeSpan.FromHours(2));
        await _harness.CommitAsync(work => work.Store.SessionMedia.Add(Media(session.Id, media)));
        await _harness.CommitAsync(work => work.Store.AgentSessions.Remove(session));

        await SweepAsync();

        (await Blobs.ExistsAsync(media, Token)).Should().BeFalse();
    }

    [Fact]
    public async Task Sweep_keeps_blobs_of_file_media_without_a_blob()
    {
        var session = await _harness.AddSessionAsync();
        var orphan = await PutAsync("orphan", TimeSpan.FromHours(2));
        var file = Media(session.Id, null);
        file.Kind = AgentMediaKindContract.File;
        file.Path = "/work/notes.txt";
        await _harness.CommitAsync(work => work.Store.SessionMedia.Add(file));

        (await SweepAsync()).Should().Be(1);
        (await Blobs.ExistsAsync(orphan, Token)).Should().BeFalse();
    }

    [Fact]
    public async Task Sweep_removes_stale_temporary_files()
    {
        var temporary = Directory.CreateDirectory(Path.Combine(BlobRoot, FileSystemBlobStore.TemporaryFolder)).FullName;
        var stale = Path.Combine(temporary, "stale.tmp");
        var fresh = Path.Combine(temporary, "fresh.tmp");
        await File.WriteAllTextAsync(stale, "x", Token);
        await File.WriteAllTextAsync(fresh, "x", Token);
        File.SetLastWriteTimeUtc(stale, _harness.Time.GetUtcNow().UtcDateTime.AddHours(-2));
        File.SetLastWriteTimeUtc(fresh, _harness.Time.GetUtcNow().UtcDateTime.AddMinutes(-10));

        await SweepAsync();

        File.Exists(stale).Should().BeFalse();
        File.Exists(fresh).Should().BeTrue();
    }

    private async Task<int> SweepAsync()
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<BlobSweeper>().SweepAsync(Token);
    }

    private async Task<string> PutAsync(string content, TimeSpan age)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var key = BlobKeys.Compute(bytes);
        await Blobs.PutAsync(key, new MemoryStream(bytes), Token);
        File.SetLastWriteTimeUtc(Path.Combine(BlobRoot, key[..2], key), (_harness.Time.GetUtcNow() - age).UtcDateTime);
        return key;
    }

    private AttachmentRecord Attachment(string key) => new()
    {
        Id = Guid.NewGuid(),
        BlobKey = key,
        Name = "a.txt",
        MediaType = "text/plain",
        SizeBytes = 1,
        CreatedAt = _harness.Time.GetUtcNow()
    };

    private SessionMediaRecord Media(Guid sessionId, string? key) => new()
    {
        Id = Guid.NewGuid(),
        SessionId = sessionId,
        Kind = AgentMediaKindContract.Image,
        Sources = 1,
        Name = "shot.png",
        MediaType = "image/png",
        BlobId = key,
        EventSequence = 1,
        CreatedAt = _harness.Time.GetUtcNow(),
        UpdatedAt = _harness.Time.GetUtcNow()
    };
}
