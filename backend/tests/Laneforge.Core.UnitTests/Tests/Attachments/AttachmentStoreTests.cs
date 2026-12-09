using System.Text;
using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Exceptions;
using Laneforge.Core.Attachments.Models;
using Laneforge.Core.Blobs;
using Laneforge.Core.Store.Options;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Laneforge.Core.UnitTests.Tests.Attachments;

public sealed class AttachmentStoreTests : StoreTestingBase
{
    private readonly FakeTimeProvider _time = new(DateTimeOffset.UtcNow);
    private readonly FileSystemBlobStore _blobs;
    private readonly AttachmentStore _store;

    public AttachmentStoreTests()
    {
        CreateDatabase().Dispose();
        var options = Options.Create(new StoreOptions { DatabasePath = TestDatabase.DatabasePath });
        _blobs = new FileSystemBlobStore(options, _time);
        _store = new AttachmentStore(_blobs, new AttachmentRows(TestDatabase.Pool), options, _time);
    }

    private static CancellationToken Token => CurrentCancellationToken;

    private string DataRoot => Path.GetDirectoryName(TestDatabase.DatabasePath)!;

    [Fact]
    public void Root_Should_LieNextToTheDatabase()
    {
        _store.Root.Should().Be(Path.Combine(DataRoot, "attachments"));
    }

    [Fact]
    public async Task StageAsync_Should_StoreContentInBlobStoreWithRow_When_ContentIsValid()
    {
        var staged = await StageAsync("shot.png", "image/png", "png-bytes");

        staged.Name.Should().Be("shot.png");
        staged.MediaType.Should().Be("image/png");
        staged.SizeBytes.Should().Be(9);
        staged.Kind.Should().Be(AttachmentKind.Image);
        staged.BlobKey.Should().Be(BlobKeys.Compute("png-bytes"u8));
        (await ReadBlobAsync(staged.BlobKey)).Should().Be("png-bytes");
        (await _store.FindStagedAsync(staged.Id, Token)).Should().Be(staged);
        (await CountRowsAsync("attachments")).Should().Be(1);
    }

    [Fact]
    public async Task StageAsync_Should_StoreSameContentOnce_When_UploadedTwice()
    {
        var first = await StageAsync("a.txt", "text/plain", "same");
        var second = await StageAsync("b.txt", "text/plain", "same");

        first.Id.Should().NotBe(second.Id);
        first.BlobKey.Should().Be(second.BlobKey);
        (await _blobs.ListAsync("", Token).ToListAsync(Token)).Should().ContainSingle();
    }

    [Theory]
    [InlineData("../../etc/passwd", "passwd")]
    [InlineData(@"C:\Users\me\shot.png", "shot.png")]
    [InlineData("..", "attachment")]
    [InlineData("", "attachment")]
    [InlineData("a:b*c?.txt", "a_b_c_.txt")]
    public async Task StageAsync_Should_SanitizeName_When_NameIsUnsafe(string name, string expected)
    {
        var staged = await StageAsync(name, "text/plain", "x");

        staged.Name.Should().Be(expected);
    }

    [Fact]
    public async Task StageAsync_Should_InferMediaType_When_BrowserSendsNone()
    {
        var staged = await StageAsync("report.pdf", null, "%PDF");

        staged.MediaType.Should().Be(AttachmentMediaTypes.Pdf);
    }

    [Fact]
    public async Task StageAsync_Should_RejectAndLeaveNothing_When_FileIsEmpty()
    {
        var stage = () => StageAsync("empty.txt", "text/plain", "");

        (await stage.Should().ThrowAsync<AttachmentRejectedException>()).WithMessage("empty.txt is empty.");
        await ShouldLeaveNothingAsync();
    }

    [Fact]
    public async Task StageAsync_Should_RejectAndLeaveNothing_When_FileExceedsLimit()
    {
        var stage = () => _store.StageAsync("big.zip", "application/zip", new EndlessStream(AttachmentLimits.MaxFileBytes + 1), Token);

        (await stage.Should().ThrowAsync<AttachmentRejectedException>()).WithMessage("big.zip is larger than 50 MB, the limit for one file.");
        await ShouldLeaveNothingAsync();
    }

    [Fact]
    public async Task ResolveStagedAsync_Should_Reject_When_TooManyAttachments()
    {
        var ids = new List<Guid>();
        for (var index = 0; index <= AttachmentLimits.MaxFilesPerMessage; index++)
        {
            ids.Add((await StageAsync($"{index}.txt", "text/plain", $"{index}")).Id);
        }

        var resolve = () => _store.ResolveStagedAsync(ids, Token);

        (await resolve.Should().ThrowAsync<AttachmentRejectedException>()).WithMessage("A message can carry at most 20 attachments.");
    }

    [Fact]
    public async Task ResolveStagedAsync_Should_Reject_When_TotalExceedsLimit()
    {
        var first = await _store.StageAsync("a.bin", null, new EndlessStream(AttachmentLimits.MaxFileBytes), Token);
        var second = await _store.StageAsync("b.bin", null, new EndlessStream(AttachmentLimits.MaxFileBytes), Token);
        var third = await StageAsync("c.txt", "text/plain", "x");

        var resolve = () => _store.ResolveStagedAsync([first.Id, second.Id, third.Id], Token);

        (await resolve.Should().ThrowAsync<AttachmentRejectedException>()).WithMessage("Attachments of one message can be at most 100 MB in total.");
    }

    [Fact]
    public async Task ResolveStagedAsync_Should_Reject_When_AttachmentIsUnknownOrCommitted()
    {
        var session = await AddSessionAsync();
        var committed = await StageAsync("a.txt", "text/plain", "a");
        await _store.CommitAsync(session.Id, [committed], Token);

        var unknown = () => _store.ResolveStagedAsync([Guid.NewGuid()], Token);
        var alreadySent = () => _store.ResolveStagedAsync([committed.Id], Token);

        (await unknown.Should().ThrowAsync<AttachmentRejectedException>()).WithMessage("An attachment was not found. Attach the file again.");
        await alreadySent.Should().ThrowAsync<AttachmentRejectedException>();
    }

    [Fact]
    public async Task CommitAsync_Should_GiveAgentARealFileInSessionFolder()
    {
        var session = await AddSessionAsync();
        var staged = await StageAsync("notes.txt", "text/plain", "hello");

        var committed = (await _store.CommitAsync(session.Id, [staged], Token)).Should().ContainSingle().Subject;

        committed.FilePath.Should().Be(Path.Combine(_store.SessionDirectory(session.Id), staged.Id.ToString("N"), "notes.txt"));
        (await File.ReadAllTextAsync(committed.FilePath, Token)).Should().Be("hello");
        (await _store.FindStagedAsync(staged.Id, Token)).Should().BeNull();
        (await _store.FindAsync(session.Id, staged.Id, Token)).Should().Be(committed);
        (await _store.FindAsync(Guid.NewGuid(), staged.Id, Token)).Should().BeNull();
    }

    [Fact]
    public async Task OpenAsync_Should_StreamFromBlobStore_When_AgentChangedItsCopy()
    {
        var session = await AddSessionAsync();
        var committed = (await _store.CommitAsync(session.Id, [await StageAsync("shot.png", "image/png", "original")], Token))[0];
        await File.WriteAllTextAsync(committed.FilePath, "tampered", Token);

        var content = await _store.OpenAsync(session.Id, committed.Id, Token);

        content!.Attachment.Should().Be(committed);
        await using (content.Content)
        {
            (await new StreamReader(content.Content).ReadToEndAsync(Token)).Should().Be("original");
        }

        (await _store.OpenAsync(session.Id, Guid.NewGuid(), Token)).Should().BeNull();
    }

    [Fact]
    public async Task DeleteStagedAsync_Should_RemoveRow_And_NotTouchCommitted()
    {
        var session = await AddSessionAsync();
        var staged = await StageAsync("a.txt", "text/plain", "a");
        var committed = (await _store.CommitAsync(session.Id, [await StageAsync("b.txt", "text/plain", "b")], Token))[0];

        (await _store.DeleteStagedAsync(staged.Id, Token)).Should().BeTrue();
        (await _store.DeleteStagedAsync(committed.Id, Token)).Should().BeFalse();

        (await _store.FindStagedAsync(staged.Id, Token)).Should().BeNull();
        (await _store.FindAsync(session.Id, committed.Id, Token)).Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteAsync_Should_RemoveOnlyGivenAttachments()
    {
        var session = await AddSessionAsync();
        var kept = (await _store.CommitAsync(session.Id, [await StageAsync("a.txt", "text/plain", "a")], Token))[0];
        var removed = (await _store.CommitAsync(session.Id, [await StageAsync("b.txt", "text/plain", "b")], Token))[0];

        await _store.DeleteAsync(session.Id, [removed.Id], Token);

        (await _store.FindAsync(session.Id, removed.Id, Token)).Should().BeNull();
        File.Exists(removed.FilePath).Should().BeFalse();
        (await _store.FindAsync(session.Id, kept.Id, Token)).Should().NotBeNull();
        File.Exists(kept.FilePath).Should().BeTrue();
    }

    [Fact]
    public async Task DeleteSession_Should_RemoveSessionFolder()
    {
        var session = await AddSessionAsync();
        await _store.CommitAsync(session.Id, [await StageAsync("a.txt", "text/plain", "a")], Token);

        _store.DeleteSession(session.Id);

        Directory.Exists(_store.SessionDirectory(session.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task SweepAsync_Should_RemoveExpiredStagedRowsAndOrphanedSessionFolders()
    {
        var expired = await StageAsync("old.txt", "text/plain", "old");
        _time.Advance(TimeSpan.FromHours(23));
        var fresh = await StageAsync("new.txt", "text/plain", "new");
        _time.Advance(TimeSpan.FromHours(2));
        var live = await AddSessionAsync();
        await _store.CommitAsync(live.Id, [await StageAsync("live.txt", "text/plain", "live")], Token);
        var orphanFolder = _store.EnsureSessionDirectory(Guid.NewGuid());

        await _store.SweepAsync(Token);

        (await _store.FindStagedAsync(expired.Id, Token)).Should().BeNull();
        (await _store.FindStagedAsync(fresh.Id, Token)).Should().NotBeNull();
        Directory.Exists(_store.SessionDirectory(live.Id)).Should().BeTrue();
        Directory.Exists(orphanFolder).Should().BeFalse();
    }

    private async Task ShouldLeaveNothingAsync()
    {
        (await CountRowsAsync("attachments")).Should().Be(0);
        (await _blobs.ListAsync("", Token).ToListAsync(Token)).Should().BeEmpty();
        (Directory.Exists(_store.Root) ? Directory.EnumerateFiles(_store.Root, "*", SearchOption.AllDirectories) : []).Should().BeEmpty();
    }

    private async Task<string> ReadBlobAsync(string key)
    {
        await using var stream = await _blobs.OpenReadAsync(key, Token);
        return await new StreamReader(stream!).ReadToEndAsync(Token);
    }

    private Task<StagedAttachment> StageAsync(string name, string? mediaType, string content) =>
        _store.StageAsync(name, mediaType, new MemoryStream(Encoding.UTF8.GetBytes(content)), Token);
}
