using System.Text;
using Laneforge.App.Abstraction.Blobs;
using Laneforge.App.Attachments;
using Laneforge.App.Attachments.Models;
using Laneforge.App.Attachments.Sweep;
using Laneforge.App.Blobs;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Attachments;

public sealed class AttachmentSweeperTests : IAsyncLifetime
{
    private readonly AppHarness _harness = AppHarness.Create().WithoutAttachmentSweepJob().Build();

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private AttachmentPaths Paths => _harness.Services.GetRequiredService<AttachmentPaths>();

    private DateTimeOffset Now => _harness.Time.GetUtcNow();

    [Fact]
    public async Task Unreferenced_rows_older_than_a_day_are_removed()
    {
        var expired = Staged(Now - AttachmentSweeper.StagedRetention - TimeSpan.FromMinutes(1));
        var fresh = Staged(Now - TimeSpan.FromHours(23));
        var session = await _harness.AddSessionAsync();
        var committed = Staged(Now - TimeSpan.FromDays(3));
        committed.CommittedAt = Now - TimeSpan.FromDays(3);
        var onTask = Staged(Now - TimeSpan.FromDays(3));
        var taskId = await _harness.AddTaskAsync();
        await _harness.CommitAsync(work =>
        {
            work.Store.Attachments.Add(expired);
            work.Store.Attachments.Add(fresh);
            work.Store.Attachments.Add(committed);
            work.Store.Attachments.Add(onTask);
            work.Store.SessionAttachments.Add(new SessionAttachmentRecord { SessionId = session.Id, AttachmentId = committed.Id });
            work.Store.TaskAttachments.Add(new TaskAttachmentRecord { TaskId = taskId, AttachmentId = onTask.Id });
        });

        await SweepAsync();

        var ids = await _harness.LoadAsync((store, token) => store.Attachments.ToListAsync(token));
        ids.Select(row => row.Id).Should().BeEquivalentTo([fresh.Id, committed.Id, onTask.Id]);
    }

    [Fact]
    public async Task Rows_whose_last_link_is_gone_are_removed_in_batches()
    {
        var taskId = await _harness.AddTaskAsync();
        var rows = new List<AttachmentRecord>();
        for (var index = 0; index < 501; index++)
        {
            rows.Add(Staged(Now - TimeSpan.FromDays(2)));
        }

        await _harness.CommitAsync(work =>
        {
            foreach (var row in rows)
            {
                work.Store.Attachments.Add(row);
                work.Store.TaskAttachments.Add(new TaskAttachmentRecord { TaskId = taskId, AttachmentId = row.Id });
            }
        });
        await SweepAsync();
        (await _harness.LoadAsync((store, token) => store.Attachments.CountAsync(token))).Should().Be(501);

        await _harness.CommitAsync(work =>
        {
            foreach (var row in rows)
            {
                work.Store.TaskAttachments.Remove(new TaskAttachmentRecord { TaskId = taskId, AttachmentId = row.Id });
            }
        });
        await SweepAsync();

        (await _harness.LoadAsync((store, token) => store.Attachments.CountAsync(token))).Should().Be(0);
    }

    [Fact]
    public async Task Folders_of_missing_and_soft_deleted_sessions_are_removed()
    {
        var active = await _harness.AddSessionAsync();
        var deleted = await _harness.AddSessionAsync(session => session.DeletedAt = Now);
        var activeFolder = Directory.CreateDirectory(Paths.Folder(active.Id, Guid.NewGuid())).FullName;
        var deletedFolder = Directory.CreateDirectory(Paths.Session(deleted.Id)).FullName;
        var missingFolder = Directory.CreateDirectory(Paths.Session(Guid.NewGuid())).FullName;
        var foreignFolder = Directory.CreateDirectory(Path.Combine(Paths.Root, "keep-me")).FullName;
        foreach (var folder in Directory.EnumerateDirectories(Paths.Root))
        {
            Directory.SetLastWriteTimeUtc(folder, (Now - TimeSpan.FromHours(2)).UtcDateTime);
        }

        await SweepAsync();

        Directory.Exists(activeFolder).Should().BeTrue();
        Directory.Exists(deletedFolder).Should().BeFalse();
        Directory.Exists(missingFolder).Should().BeFalse();
        Directory.Exists(foreignFolder).Should().BeTrue();
    }

    [Fact]
    public async Task Folder_of_a_session_that_is_still_being_started_is_kept()
    {
        var folder = Directory.CreateDirectory(Paths.Session(Guid.NewGuid())).FullName;
        Directory.SetLastWriteTimeUtc(folder, (Now - TimeSpan.FromMinutes(5)).UtcDateTime);

        await SweepAsync();

        Directory.Exists(folder).Should().BeTrue();
    }

    [Fact]
    public async Task Old_temporary_uploads_are_removed()
    {
        Directory.CreateDirectory(Paths.Uploads);
        var old = Path.Combine(Paths.Uploads, "old.tmp");
        var recent = Path.Combine(Paths.Uploads, "recent.tmp");
        await File.WriteAllTextAsync(old, "x", Token);
        await File.WriteAllTextAsync(recent, "x", Token);
        File.SetLastWriteTimeUtc(old, (Now - TimeSpan.FromHours(2)).UtcDateTime);
        File.SetLastWriteTimeUtc(recent, (Now - TimeSpan.FromMinutes(5)).UtcDateTime);

        await SweepAsync();

        File.Exists(old).Should().BeFalse();
        File.Exists(recent).Should().BeTrue();
    }

    [Fact]
    public async Task Blob_sweep_runs_after_the_rows_are_gone()
    {
        var bytes = Encoding.UTF8.GetBytes("expired");
        var key = BlobKeys.Compute(bytes);
        var blobs = _harness.Services.GetRequiredService<IBlobStore>();
        await blobs.PutAsync(key, new MemoryStream(bytes), Token);
        File.SetLastWriteTimeUtc(Path.Combine(_harness.Services.GetRequiredService<ILaneforgeDirectories>().Blobs, key[..2], key), (Now - TimeSpan.FromDays(2)).UtcDateTime);
        var expired = Staged(Now - TimeSpan.FromDays(2));
        expired.BlobKey = key;
        await _harness.CommitAsync(work => work.Store.Attachments.Add(expired));

        await SweepAsync();

        (await blobs.ExistsAsync(key, Token)).Should().BeFalse();
    }

    [Fact]
    public async Task Sweep_without_an_attachments_folder_does_nothing()
    {
        if (Directory.Exists(Paths.Root))
        {
            Directory.Delete(Paths.Root, true);
        }

        var sweep = SweepAsync;

        await sweep.Should().NotThrowAsync();
    }

    private async Task SweepAsync()
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AttachmentSweeper>().RunAsync(Token);
    }

    private static AttachmentRecord Staged(DateTimeOffset createdAt) => new()
    {
        Id = Guid.NewGuid(),
        BlobKey = BlobKeys.Compute(Guid.NewGuid().ToByteArray()),
        Name = "a.txt",
        MediaType = "text/plain",
        SizeBytes = 1,
        CreatedAt = createdAt
    };
}
