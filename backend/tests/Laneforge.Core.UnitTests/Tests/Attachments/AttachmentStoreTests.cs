using System.Text;
using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Exceptions;
using Laneforge.Core.Attachments.Models;
using Laneforge.Core.Store.Options;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Laneforge.Core.UnitTests.Tests.Attachments;

public sealed class AttachmentStoreTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("laneforge-attachments-").FullName;
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero));
    private readonly AttachmentStore _store;

    public AttachmentStoreTests()
    {
        _store = new AttachmentStore(
            Options.Create(new StoreOptions { DatabasePath = Path.Combine(_root, "laneforge.db") }),
            _time);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public void Root_Should_LieNextToTheDatabase()
    {
        _store.Root.Should().Be(Path.Combine(_root, "attachments"));
    }

    [Fact]
    public async Task StageAsync_Should_StoreFileWithMetadata_When_ContentIsValid()
    {
        var staged = await StageAsync("shot.png", "image/png", "png-bytes");

        staged.Name.Should().Be("shot.png");
        staged.MediaType.Should().Be("image/png");
        staged.SizeBytes.Should().Be(9);
        staged.Kind.Should().Be(AttachmentKind.Image);
        staged.FilePath.Should().StartWith(Path.Combine(_store.Root, "staged"));
        (await File.ReadAllTextAsync(staged.FilePath, Token)).Should().Be("png-bytes");
        _store.FindStaged(staged.Id).Should().Be(staged);
    }

    [Theory]
    [InlineData("../../etc/passwd", "passwd")]
    [InlineData(@"C:\Users\me\shot.png", "shot.png")]
    [InlineData("..", "attachment")]
    [InlineData("", "attachment")]
    [InlineData("laneforge-attachment.json", "_laneforge-attachment.json")]
    [InlineData("a:b*c?.txt", "a_b_c_.txt")]
    public async Task StageAsync_Should_SanitizeName_When_NameIsUnsafe(string name, string expected)
    {
        var staged = await StageAsync(name, "text/plain", "x");

        staged.Name.Should().Be(expected);
        Path.GetDirectoryName(staged.FilePath).Should().StartWith(_store.Root);
    }

    [Fact]
    public async Task StageAsync_Should_InferMediaType_When_BrowserSendsNone()
    {
        var staged = await StageAsync("report.pdf", null, "%PDF");

        staged.MediaType.Should().Be(AttachmentMediaTypes.Pdf);
    }

    [Fact]
    public async Task StageAsync_Should_Reject_When_FileIsEmpty()
    {
        var stage = () => StageAsync("empty.txt", "text/plain", "");

        (await stage.Should().ThrowAsync<AttachmentRejectedException>()).WithMessage("empty.txt is empty.");
        Directory.EnumerateDirectories(Path.Combine(_store.Root, "staged")).Should().BeEmpty();
    }

    [Fact]
    public async Task StageAsync_Should_RejectAndCleanUp_When_FileExceedsLimit()
    {
        var stage = () => _store.StageAsync("big.zip", "application/zip", new EndlessStream(AttachmentLimits.MaxFileBytes + 1), Token);

        (await stage.Should().ThrowAsync<AttachmentRejectedException>()).WithMessage("big.zip is larger than 50 MB, the limit for one file.");
        Directory.EnumerateDirectories(Path.Combine(_store.Root, "staged")).Should().BeEmpty();
    }

    [Fact]
    public async Task ResolveStaged_Should_Reject_When_TooManyAttachments()
    {
        var ids = new List<Guid>();
        for (var index = 0; index <= AttachmentLimits.MaxFilesPerMessage; index++)
        {
            ids.Add((await StageAsync($"{index}.txt", "text/plain", "x")).Id);
        }

        var resolve = () => _store.ResolveStaged(ids);

        resolve.Should().Throw<AttachmentRejectedException>().WithMessage("A message can carry at most 20 attachments.");
    }

    [Fact]
    public async Task ResolveStaged_Should_Reject_When_TotalExceedsLimit()
    {
        var first = await _store.StageAsync("a.bin", null, new EndlessStream(AttachmentLimits.MaxFileBytes), Token);
        var second = await _store.StageAsync("b.bin", null, new EndlessStream(AttachmentLimits.MaxFileBytes), Token);
        var third = await StageAsync("c.txt", "text/plain", "x");

        var resolve = () => _store.ResolveStaged([first.Id, second.Id, third.Id]);

        resolve.Should().Throw<AttachmentRejectedException>().WithMessage("Attachments of one message can be at most 100 MB in total.");
    }

    [Fact]
    public void ResolveStaged_Should_Reject_When_AttachmentIsUnknown()
    {
        var resolve = () => _store.ResolveStaged([Guid.NewGuid()]);

        resolve.Should().Throw<AttachmentRejectedException>().WithMessage("An attachment was not found. Attach the file again.");
    }

    [Fact]
    public async Task Commit_Should_MoveIntoSessionFolder_When_MessageIsSent()
    {
        var sessionId = Guid.NewGuid();
        var staged = await StageAsync("notes.txt", "text/plain", "hello");

        var committed = _store.Commit(sessionId, [staged]).Should().ContainSingle().Subject;

        committed.FilePath.Should().Be(Path.Combine(_store.SessionDirectory(sessionId), staged.Id.ToString("N"), "notes.txt"));
        File.Exists(committed.FilePath).Should().BeTrue();
        _store.FindStaged(staged.Id).Should().BeNull();
        _store.Find(sessionId, staged.Id).Should().Be(committed);
    }

    [Fact]
    public async Task Delete_Should_RemoveOnlyGivenAttachments()
    {
        var sessionId = Guid.NewGuid();
        var kept = _store.Commit(sessionId, [await StageAsync("a.txt", "text/plain", "a")])[0];
        var removed = _store.Commit(sessionId, [await StageAsync("b.txt", "text/plain", "b")])[0];

        _store.Delete(sessionId, [removed.Id]);

        _store.Find(sessionId, removed.Id).Should().BeNull();
        _store.Find(sessionId, kept.Id).Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteSession_Should_RemoveSessionFolder()
    {
        var sessionId = Guid.NewGuid();
        _store.Commit(sessionId, [await StageAsync("a.txt", "text/plain", "a")]);

        _store.DeleteSession(sessionId);

        Directory.Exists(_store.SessionDirectory(sessionId)).Should().BeFalse();
    }

    [Fact]
    public async Task Sweep_Should_RemoveExpiredStagedAndOrphanedSessions()
    {
        var expired = await StageAsync("old.txt", "text/plain", "old");
        Directory.SetLastWriteTimeUtc(Path.GetDirectoryName(expired.FilePath)!, _time.GetUtcNow().UtcDateTime.AddHours(-25));
        var fresh = await StageAsync("new.txt", "text/plain", "new");
        Directory.SetLastWriteTimeUtc(Path.GetDirectoryName(fresh.FilePath)!, _time.GetUtcNow().UtcDateTime.AddHours(-1));
        var liveSession = Guid.NewGuid();
        var orphanSession = Guid.NewGuid();
        _store.Commit(liveSession, [await StageAsync("live.txt", "text/plain", "live")]);
        _store.Commit(orphanSession, [await StageAsync("orphan.txt", "text/plain", "orphan")]);

        _store.Sweep(new HashSet<Guid> { liveSession });

        _store.FindStaged(expired.Id).Should().BeNull();
        _store.FindStaged(fresh.Id).Should().NotBeNull();
        Directory.Exists(_store.SessionDirectory(liveSession)).Should().BeTrue();
        Directory.Exists(_store.SessionDirectory(orphanSession)).Should().BeFalse();
    }

    private Task<StoredAttachment> StageAsync(string name, string? mediaType, string content) =>
        _store.StageAsync(name, mediaType, new MemoryStream(Encoding.UTF8.GetBytes(content)), Token);
}
