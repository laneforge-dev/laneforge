using System.Text;
using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Attachments;
using Laneforge.App.Abstraction.Blobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments;
using Laneforge.App.Attachments.Models;
using Laneforge.App.Blobs;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Attachments;

public sealed class AttachmentStoreTests : IAsyncLifetime
{
    private readonly CountingBufferPool _pool = new();
    private readonly AppHarness _harness;

    public AttachmentStoreTests()
    {
        _harness = AppHarness.Create().WithoutAttachmentSweepJob().WithBufferPool(_pool).Build();
    }

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private AttachmentPaths Paths => _harness.Services.GetRequiredService<AttachmentPaths>();

    private IBlobStore Blobs => _harness.Services.GetRequiredService<IBlobStore>();

    [Fact]
    public void Attachments_live_under_the_data_root()
    {
        Paths.Root.Should().Be(Path.Combine(_harness.DataRoot, "attachments"));
        Paths.Uploads.Should().Be(Path.Combine(_harness.DataRoot, "attachments", ".uploads"));
    }

    [Fact]
    public async Task Stage_stores_the_content_in_the_blob_store_with_a_staged_row()
    {
        var staged = await StageAsync("shot.png", "image/png", "png-bytes");

        staged.Should().BeEquivalentTo(new { Name = "shot.png", MediaType = "image/png", SizeBytes = 9L, IsImage = true, BlobKey = BlobKeys.Compute("png-bytes"u8) });
        (await ReadBlobAsync(staged.BlobKey)).Should().Be("png-bytes");
        var row = (await RowsAsync()).Should().ContainSingle().Subject;
        row.Id.Should().Be(staged.Id);
        (await SessionLinksAsync()).Should().BeEmpty();
        row.CreatedAt.Should().Be(_harness.Time.GetUtcNow());
        UploadFiles().Should().BeEmpty();
    }

    [Fact]
    public async Task Stage_keeps_one_blob_for_the_same_content()
    {
        var first = await StageAsync("a.txt", "text/plain", "same");
        var second = await StageAsync("b.txt", "text/plain", "same");

        first.Id.Should().NotBe(second.Id);
        first.BlobKey.Should().Be(second.BlobKey);
        (await Blobs.ListAsync("", Token).ToListAsync(Token)).Should().ContainSingle();
    }

    [Theory]
    [InlineData("../../etc/passwd", "passwd")]
    [InlineData("", "attachment")]
    public async Task Stage_sanitizes_the_name(string name, string expected) =>
        (await StageAsync(name, "text/plain", "x")).Name.Should().Be(expected);

    [Fact]
    public async Task Stage_infers_the_media_type_when_none_is_sent() =>
        (await StageAsync("report.pdf", null, "%PDF")).MediaType.Should().Be(AttachmentMediaTypes.Pdf);

    [Fact]
    public async Task Empty_file_is_rejected_and_leaves_nothing()
    {
        var stage = () => StageAsync("empty.txt", "text/plain", "");

        (await stage.Should().ThrowAsync<AttachmentRejectedException>()).WithMessage("empty.txt is empty.");
        await ShouldLeaveNothingAsync();
    }

    [Fact]
    public async Task Too_large_file_is_rejected_and_leaves_nothing()
    {
        var stage = async () =>
        {
            await using var scope = _harness.Services.CreateAsyncScope();
            await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
            await scope.ServiceProvider.GetRequiredService<AttachmentStore>().StageAsync(work, "big.zip", "application/zip", new EndlessStream(AttachmentLimits.MaxFileBytes + 1), Token);
            await work.CommitAsync(Token);
        };

        (await stage.Should().ThrowAsync<AttachmentRejectedException>()).WithMessage("big.zip is larger than 50 MB, the limit for one file.");
        await ShouldLeaveNothingAsync();
    }

    [Fact]
    public async Task Commit_rejects_more_than_the_file_limit()
    {
        var session = await _harness.AddSessionAsync();
        List<Guid> ids = [];
        for (var index = 0; index <= AttachmentLimits.MaxFilesPerMessage; index++)
        {
            ids.Add(Guid.NewGuid());
        }

        var commit = () => CommitAsync(session.Id, ids);

        (await commit.Should().ThrowAsync<AttachmentRejectedException>()).WithMessage("A message can carry at most 20 attachments.");
    }

    [Fact]
    public async Task Commit_counts_repeated_ids_once()
    {
        var session = await _harness.AddSessionAsync();
        var staged = await StageAsync("a.txt", "text/plain", "a");

        var committed = await CommitAsync(session.Id, [staged.Id, staged.Id]);

        committed.Should().ContainSingle();
    }

    [Fact]
    public async Task Commit_rejects_a_total_over_the_message_limit()
    {
        var session = await _harness.AddSessionAsync();
        var first = await AddStagedRowAsync(AttachmentLimits.MaxFileBytes);
        var second = await AddStagedRowAsync(AttachmentLimits.MaxFileBytes);
        var third = await AddStagedRowAsync(1);

        var commit = () => CommitAsync(session.Id, [first, second, third]);

        (await commit.Should().ThrowAsync<AttachmentRejectedException>()).WithMessage("Attachments of one message can be at most 100 MB in total.");
    }

    [Fact]
    public async Task Commit_rejects_unknown_and_already_committed_attachments()
    {
        var session = await _harness.AddSessionAsync();
        var committed = await StageAsync("a.txt", "text/plain", "a");
        await CommitAsync(session.Id, [committed.Id]);

        var unknown = () => CommitAsync(session.Id, [Guid.NewGuid()]);
        var alreadySent = () => CommitAsync(session.Id, [committed.Id]);

        (await unknown.Should().ThrowAsync<AttachmentRejectedException>()).WithMessage("An attachment was not found. Attach the file again.");
        (await alreadySent.Should().ThrowAsync<AttachmentRejectedException>()).WithMessage("An attachment was not found. Attach the file again.");
    }

    [Fact]
    public async Task Commit_materializes_files_and_moves_rows_in_the_callers_unit_of_work()
    {
        var session = await _harness.AddSessionAsync();
        var notes = await StageAsync("notes.txt", "text/plain", "hello");
        var shot = await StageAsync("shot.png", "image/png", "png");
        await using var scope = _harness.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();

        var committed = await scope.ServiceProvider.GetRequiredService<AttachmentStore>().CommitAsync(work, session.Id, [shot.Id, notes.Id], Token);

        committed.Select(attachment => attachment.Id).Should().Equal(shot.Id, notes.Id);
        committed[1].Should().Be(new AgentAttachment(notes.Id, "notes.txt", Path.Combine(Paths.Session(session.Id), notes.Id.ToString("N"), "notes.txt"), "text/plain", 5));
        (await File.ReadAllTextAsync(committed[1].Path, Token)).Should().Be("hello");
        (await SessionLinksAsync()).Should().BeEmpty();

        await work.CommitAsync(Token);

        (await SessionLinksAsync()).Select(link => (link.SessionId, link.AttachmentId)).Should().BeEquivalentTo([(session.Id, shot.Id), (session.Id, notes.Id)]);
        (await RowsAsync()).Should().AllSatisfy(row => row.CommittedAt.Should().Be(_harness.Time.GetUtcNow()));
    }

    [Fact]
    public async Task Disposing_without_commit_keeps_rows_staged_and_folders_can_be_removed()
    {
        var session = await _harness.AddSessionAsync();
        var staged = await StageAsync("notes.txt", "text/plain", "hello");
        IReadOnlyList<AgentAttachment> committed;
        await using (var scope = _harness.Services.CreateAsyncScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<AttachmentStore>();
            await using (var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin())
            {
                committed = await store.CommitAsync(work, session.Id, [staged.Id], Token);
            }

            store.RemoveFolders(session.Id, committed);
        }

        (await RowsAsync()).Should().ContainSingle();
        (await SessionLinksAsync()).Should().BeEmpty();
        Directory.Exists(Paths.Folder(session.Id, staged.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Open_streams_from_the_blob_store_even_when_the_agent_changed_its_copy()
    {
        var session = await _harness.AddSessionAsync();
        var committed = (await CommitAsync(session.Id, [(await StageAsync("shot.png", "image/png", "original")).Id]))[0];
        await File.WriteAllTextAsync(committed.Path, "tampered", Token);
        await using var scope = _harness.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<AttachmentStore>();
        var reader = scope.ServiceProvider.GetRequiredService<ILaneforgeStore>();

        var content = await store.OpenAsync(reader, session.Id, committed.Id, Token);

        content.Should().NotBeNull();
        content!.Should().BeEquivalentTo(new { Name = "shot.png", MediaType = "image/png", SizeBytes = 8L, IsImage = true });
        await using (content.Content)
        {
            (await new StreamReader(content.Content).ReadToEndAsync(Token)).Should().Be("original");
        }

        (await store.OpenAsync(reader, session.Id, Guid.NewGuid(), Token)).Should().BeNull();
        (await store.OpenAsync(reader, Guid.NewGuid(), committed.Id, Token)).Should().BeNull();
    }

    [Fact]
    public async Task Committed_attachments_are_found_by_session()
    {
        var session = await _harness.AddSessionAsync();
        var committed = await CommitAsync(session.Id, [(await StageAsync("a.txt", "text/plain", "a")).Id]);
        await using var scope = _harness.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<AttachmentStore>();
        var reader = scope.ServiceProvider.GetRequiredService<ILaneforgeStore>();

        (await store.FindCommittedAsync(reader, session.Id, [committed[0].Id, Guid.NewGuid()], Token)).Should().Equal(committed);
        (await store.FindCommittedAsync(reader, Guid.NewGuid(), [committed[0].Id], Token)).Should().BeEmpty();
    }

    [Fact]
    public async Task Delete_staged_removes_only_staged_rows()
    {
        var session = await _harness.AddSessionAsync();
        var staged = await StageAsync("a.txt", "text/plain", "a");
        var committed = (await CommitAsync(session.Id, [(await StageAsync("b.txt", "text/plain", "b")).Id]))[0];
        await using var scope = _harness.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<AttachmentStore>();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();

        (await store.DeleteStagedAsync(work, staged.Id, Token)).Should().BeTrue();
        (await store.DeleteStagedAsync(work, committed.Id, Token)).Should().BeFalse();
        await work.CommitAsync(Token);

        (await RowsAsync()).Should().ContainSingle().Which.Id.Should().Be(committed.Id);
    }

    [Fact]
    public async Task Delete_session_removes_rows_and_the_session_folder()
    {
        var session = await _harness.AddSessionAsync();
        var other = await _harness.AddSessionAsync();
        await CommitAsync(session.Id, [(await StageAsync("a.txt", "text/plain", "a")).Id]);
        var kept = (await CommitAsync(other.Id, [(await StageAsync("b.txt", "text/plain", "b")).Id]))[0];
        await using (var scope = _harness.Services.CreateAsyncScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<AttachmentStore>();
            await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
            await store.DeleteSessionAsync(work, session.Id, Token);
            await work.CommitAsync(Token);
            store.RemoveSessionFolder(session.Id);
            store.SessionDirectory(session.Id).Should().Be(Paths.Session(session.Id));
        }

        (await RowsAsync()).Should().ContainSingle().Which.Id.Should().Be(kept.Id);
        Directory.Exists(Paths.Session(session.Id)).Should().BeFalse();
        File.Exists(kept.Path).Should().BeTrue();
    }

    [Fact]
    public async Task Stage_and_commit_return_every_pooled_buffer()
    {
        var session = await _harness.AddSessionAsync();
        var staged = await StageAsync("notes.txt", "text/plain", new string('x', 200_000));

        await CommitAsync(session.Id, [staged.Id]);

        _pool.TotalRented.Should().BeGreaterThan(0);
        _pool.HaveNoOutstandingRentals();
    }

    private async Task<StagedAttachment> StageAsync(string name, string? mediaType, string content)
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        var staged = await scope.ServiceProvider.GetRequiredService<AttachmentStore>().StageAsync(work, name, mediaType, new MemoryStream(Encoding.UTF8.GetBytes(content)), Token);
        await work.CommitAsync(Token);
        return staged;
    }

    private async Task<IReadOnlyList<AgentAttachment>> CommitAsync(Guid sessionId, IReadOnlyList<Guid> ids)
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        var committed = await scope.ServiceProvider.GetRequiredService<AttachmentStore>().CommitAsync(work, sessionId, ids, Token);
        await work.CommitAsync(Token);
        return committed;
    }

    private async Task<Guid> AddStagedRowAsync(long sizeBytes)
    {
        var row = new AttachmentRecord
        {
            Id = Guid.NewGuid(),
            BlobKey = BlobKeys.Compute(Guid.NewGuid().ToByteArray()),
            Name = "big.bin",
            MediaType = AttachmentMediaTypes.Unknown,
            SizeBytes = sizeBytes,
            CreatedAt = _harness.Time.GetUtcNow()
        };
        await _harness.CommitAsync(work => work.Store.Attachments.Add(row));
        return row.Id;
    }

    [Fact]
    public async Task A_task_attachment_can_be_linked_to_a_session_without_a_copy()
    {
        var session = await _harness.AddSessionAsync();
        var staged = await StageAsync("spec.png", "image/png", "spec");
        var taskId = await _harness.AddTaskAsync();
        await LinkAsync((links, work) => links.LinkToTaskAsync(work, taskId, staged.Id, Token));

        var committed = await LinkToSessionAsync(session.Id, [staged.Id]);

        committed.Should().ContainSingle().Which.Id.Should().Be(staged.Id);
        (await RowsAsync()).Should().ContainSingle();
        (await SessionLinksAsync()).Should().ContainSingle().Which.SessionId.Should().Be(session.Id);
        (await TaskLinksAsync()).Should().ContainSingle().Which.TaskId.Should().Be(taskId);
    }

    [Fact]
    public async Task Task_links_are_listed_in_upload_order_and_can_be_removed()
    {
        var taskId = await _harness.AddTaskAsync();
        var first = await StageAsync("a.txt", "text/plain", "a");
        _harness.Time.Advance(TimeSpan.FromSeconds(1));
        var second = await StageAsync("b.png", "image/png", "b");
        await LinkAsync(async (links, work) =>
        {
            await links.LinkToTaskAsync(work, taskId, second.Id, Token);
            await links.LinkToTaskAsync(work, taskId, first.Id, Token);
        });
        await LinkAsync((links, work) => links.LinkToTaskAsync(work, taskId, first.Id, Token));

        var listed = await ListForTaskAsync(taskId);

        listed.Select(attachment => attachment.Name).Should().Equal("a.txt", "b.png");
        listed[1].IsImage.Should().BeTrue();
        (await ListForTaskAsync(Guid.NewGuid())).Should().BeEmpty();

        var removed = false;
        await LinkAsync(async (links, work) => removed = await links.UnlinkFromTaskAsync(work, taskId, first.Id, Token));
        removed.Should().BeTrue();
        (await ListForTaskAsync(taskId)).Should().ContainSingle().Which.Id.Should().Be(second.Id);
    }

    [Fact]
    public async Task Linking_an_unknown_attachment_to_a_task_is_not_found()
    {
        var link = () => LinkAsync((links, work) => links.LinkToTaskAsync(work, Guid.NewGuid(), Guid.NewGuid(), Token));

        (await link.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.AttachmentNotFound);
    }

    [Fact]
    public async Task A_task_attachment_is_not_staged()
    {
        var staged = await StageAsync("a.txt", "text/plain", "a");
        var taskId = await _harness.AddTaskAsync();
        await LinkAsync((links, work) => links.LinkToTaskAsync(work, taskId, staged.Id, Token));
        await using var scope = _harness.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();

        (await scope.ServiceProvider.GetRequiredService<AttachmentStore>().DeleteStagedAsync(work, staged.Id, Token)).Should().BeFalse();
    }

    [Fact]
    public async Task Delete_session_keeps_attachments_still_linked_to_a_task()
    {
        var session = await _harness.AddSessionAsync();
        var taskId = await _harness.AddTaskAsync();
        var shared = await StageAsync("a.txt", "text/plain", "a");
        await LinkAsync((links, work) => links.LinkToTaskAsync(work, taskId, shared.Id, Token));
        await LinkToSessionAsync(session.Id, [shared.Id]);
        await using (var scope = _harness.Services.CreateAsyncScope())
        {
            await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
            await scope.ServiceProvider.GetRequiredService<AttachmentStore>().DeleteSessionAsync(work, session.Id, Token);
            await work.CommitAsync(Token);
        }

        (await RowsAsync()).Should().ContainSingle().Which.Id.Should().Be(shared.Id);
        (await SessionLinksAsync()).Should().BeEmpty();
        (await TaskLinksAsync()).Should().ContainSingle();
    }

    private async Task LinkAsync(Func<IAttachmentLinks, IUnitOfWork, Task> action)
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        await action(scope.ServiceProvider.GetRequiredService<IAttachmentLinks>(), work);
        await work.CommitAsync(Token);
    }

    private async Task<IReadOnlyList<AgentAttachment>> LinkToSessionAsync(Guid sessionId, IReadOnlyList<Guid> ids)
    {
        IReadOnlyList<AgentAttachment> committed = [];
        await LinkAsync(async (links, work) => committed = await links.LinkToSessionAsync(work, sessionId, ids, Token));
        return committed;
    }

    private async Task<IReadOnlyList<LinkedAttachment>> ListForTaskAsync(Guid taskId)
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAttachmentLinks>().ListForTaskAsync(scope.ServiceProvider.GetRequiredService<ILaneforgeStore>(), taskId, Token);
    }

    private Task<IReadOnlyList<SessionAttachmentRecord>> SessionLinksAsync() =>
        _harness.LoadAsync((store, token) => store.SessionAttachments.ToListAsync(token));

    private Task<IReadOnlyList<TaskAttachmentRecord>> TaskLinksAsync() =>
        _harness.LoadAsync((store, token) => store.TaskAttachments.ToListAsync(token));

    private Task<IReadOnlyList<AttachmentRecord>> RowsAsync() =>
        _harness.LoadAsync((store, token) => store.Attachments.ToListAsync(token));

    private async Task<string> ReadBlobAsync(string key)
    {
        await using var stream = await Blobs.OpenReadAsync(key, Token);
        return await new StreamReader(stream!).ReadToEndAsync(Token);
    }

    private IEnumerable<string> UploadFiles() =>
        Directory.Exists(Paths.Uploads) ? Directory.EnumerateFiles(Paths.Uploads) : [];

    private async Task ShouldLeaveNothingAsync()
    {
        (await RowsAsync()).Should().BeEmpty();
        (await Blobs.ListAsync("", Token).ToListAsync(Token)).Should().BeEmpty();
        (Directory.Exists(Paths.Root) ? Directory.EnumerateFiles(Paths.Root, "*", SearchOption.AllDirectories) : []).Should().BeEmpty();
    }
}
