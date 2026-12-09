using System.Security.Cryptography;
using Laneforge.Core.Events;
using Laneforge.Core.Media;
using Laneforge.Core.Media.Events;
using Laneforge.Core.Media.Models;
using Laneforge.Core.Store.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Laneforge.Core.UnitTests.Tests.Media;

public sealed class SessionMediaRegistryTests : StoreTestingBase
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly RecordingBlobStore _blobs = new();
    private readonly List<SessionMedia> _changes = [];
    private readonly FakeTimeProvider _time = new(StoreFactory.At(0));

    public SessionMediaRegistryTests()
    {
        Directory.CreateDirectory(_root);
    }

    [Fact]
    public async Task RegisterAsync_Should_StoreImageOnceAndMergeSources_When_SameContentIsRegisteredAgain()
    {
        var session = await AddSessionAsync();

        var first = await RegisterAsync(session.Id, 1, Image(MediaSources.Tool));
        var second = await RegisterAsync(session.Id, 3, Image(MediaSources.Generated, "again.png"));

        second.Single().Id.Should().Be(first.Single().Id);
        _blobs.PutCount.Should().Be(1);
        _blobs.Keys.Should().Equal(Convert.ToHexStringLower(SHA256.HashData(Png)));
        var media = (await ListAsync(session.Id)).Items.Should().ContainSingle().Subject;
        media.Should().BeEquivalentTo(new
        {
            Kind = MediaKind.Image,
            Sources = MediaSources.Tool | MediaSources.Generated,
            Name = "again.png",
            MediaType = "image/png",
            SizeBytes = (long)Png.Length,
            BlobKey = _blobs.Keys.Single(),
            EventSequence = 3L
        });
    }

    [Fact]
    public async Task RegisterAsync_Should_KeepOneRowPerPath_When_FileIsReferencedAgain()
    {
        var session = await AddSessionAsync();
        var path = WriteFile("report.md", "hello");

        var first = await RegisterAsync(session.Id, 2, File(path, MediaSources.Mentioned, line: 4));
        var second = await RegisterAsync(session.Id, 5, File(path, MediaSources.Written));

        second.Single().Id.Should().Be(first.Single().Id);
        first.Single().Line.Should().Be(4);
        var media = (await ListAsync(session.Id)).Items.Should().ContainSingle().Subject;
        media.Should().BeEquivalentTo(new
        {
            Kind = MediaKind.File,
            Sources = MediaSources.Mentioned | MediaSources.Written,
            Name = "report.md",
            MediaType = "text/markdown",
            SizeBytes = 5L,
            Path = path,
            EventSequence = 5L
        });
    }

    [Fact]
    public async Task RegisterAsync_Should_MatchPathIgnoringCase_When_RunningOnWindows()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Paths are case-insensitive on Windows only.");
        var session = await AddSessionAsync();
        var path = WriteFile("Notes.txt", "x");

        await RegisterAsync(session.Id, 1, File(path, MediaSources.Written));
        await RegisterAsync(session.Id, 2, File(path.ToUpperInvariant(), MediaSources.Mentioned));

        (await ListAsync(session.Id)).Items.Should().ContainSingle()
            .Which.Sources.Should().Be(MediaSources.Written | MediaSources.Mentioned);
    }

    [Fact]
    public async Task RegisterAsync_Should_KeepLatestSequence_When_OlderOccurrenceArrives()
    {
        var session = await AddSessionAsync();
        var path = WriteFile("a.txt", "x");

        await RegisterAsync(session.Id, 7, File(path, MediaSources.Written));
        await RegisterAsync(session.Id, 2, File(path, MediaSources.Mentioned));

        (await ListAsync(session.Id)).Items.Single().EventSequence.Should().Be(7);
    }

    [Fact]
    public async Task RegisterAsync_Should_LinkExistingMedia_When_CaptureCarriesMediaId()
    {
        var session = await AddSessionAsync();
        var path = WriteFile("deliverable.pdf", "%PDF");
        var shared = (await RegisterAsync(session.Id, 3, File(path, MediaSources.Sent))).Single();

        var linked = await RegisterAsync(
            session.Id,
            4,
            new MediaCapture(MediaKind.File, MediaSources.Sent, "", Caption: "Final report", MediaId: shared.Id));

        linked.Single().Should().BeEquivalentTo(new { shared.Id, Path = path, Caption = "Final report", MediaType = "application/pdf" });
        (await ListAsync(session.Id)).Items.Single().EventSequence.Should().Be(4);
    }

    [Fact]
    public async Task RegisterAsync_Should_SkipCapture_When_MediaIdBelongsToNoMediaOfTheSession()
    {
        var session = await AddSessionAsync();
        var other = await AddSessionAsync();
        var foreign = (await RegisterAsync(other.Id, 1, File(WriteFile("b.txt", "x"), MediaSources.Sent))).Single();

        var references = await RegisterAsync(
            session.Id,
            2,
            new MediaCapture(MediaKind.File, MediaSources.Sent, "", MediaId: foreign.Id),
            new MediaCapture(MediaKind.File, MediaSources.Sent, "", MediaId: Guid.NewGuid()));

        references.Should().BeEmpty();
        (await ListAsync(session.Id)).Total.Should().Be(0);
    }

    [Fact]
    public async Task RegisterAsync_Should_SkipCapture_When_PathIsRelativeOrImageHasNoContent()
    {
        var session = await AddSessionAsync();

        var references = await RegisterAsync(
            session.Id,
            1,
            new MediaCapture(MediaKind.File, MediaSources.Mentioned, "a.txt", Path: "relative/a.txt"),
            new MediaCapture(MediaKind.Image, MediaSources.Tool, "shot.png"));

        references.Should().BeEmpty();
    }

    [Fact]
    public async Task RegisterAsync_Should_TurnFileIntoImage_When_ImageOfTheSamePathArrives()
    {
        var session = await AddSessionAsync();
        var path = WriteFile("chart.png", "png");
        var file = (await RegisterAsync(session.Id, 1, File(path, MediaSources.Mentioned))).Single();

        var image = (await RegisterAsync(session.Id, 2, Image(MediaSources.Generated, "chart.png") with { Path = path })).Single();

        image.Id.Should().Be(file.Id);
        (await ListAsync(session.Id)).Items.Single().Should().BeEquivalentTo(new
        {
            Kind = MediaKind.Image,
            Sources = MediaSources.Mentioned | MediaSources.Generated,
            Path = path,
            BlobKey = _blobs.Keys.Single()
        });
    }

    [Fact]
    public async Task RegisterAsync_Should_PublishChange_Only_When_MediaIsAddedOrChanged()
    {
        var session = await AddSessionAsync();
        var path = WriteFile("c.txt", "x");

        await RegisterAsync(session.Id, 1, File(path, MediaSources.Written));
        await RegisterAsync(session.Id, 1, File(path, MediaSources.Written));
        await RegisterAsync(session.Id, 2, File(path, MediaSources.Written));

        _changes.Select(change => change.EventSequence).Should().Equal(1, 2);
    }

    [Fact]
    public async Task ListAsync_Should_PageNewestFirst_When_LimitIsSmallerThanTotal()
    {
        var session = await AddSessionAsync();
        await RegisterFilesAsync(session.Id, 5);

        var first = await ListAsync(session.Id, new MediaQuery(Limit: 2));
        var second = await ListAsync(session.Id, new MediaQuery(Before: first.NextCursor, Limit: 2));
        var third = await ListAsync(session.Id, new MediaQuery(Before: second.NextCursor, Limit: 2));

        first.Items.Select(item => item.EventSequence).Should().Equal(5, 4);
        second.Items.Select(item => item.EventSequence).Should().Equal(3, 2);
        third.Items.Select(item => item.EventSequence).Should().Equal(1);
        third.NextCursor.Should().BeNull();
        new[] { first.Total, second.Total, third.Total }.Should().AllBeEquivalentTo(5);
    }

    [Fact]
    public async Task ListAsync_Should_FilterByKindAndSources_When_FiltersAreGiven()
    {
        var session = await AddSessionAsync();
        await RegisterAsync(session.Id, 1, Image(MediaSources.Tool));
        await RegisterAsync(session.Id, 2, File(WriteFile("w.txt", "x"), MediaSources.Written));
        await RegisterAsync(session.Id, 3, File(WriteFile("m.txt", "x"), MediaSources.Mentioned));

        var images = await ListAsync(session.Id, new MediaQuery(Kind: MediaKind.Image));
        var outputs = await ListAsync(session.Id, new MediaQuery(Sources: MediaSources.Written | MediaSources.Generated));
        var mentionedFiles = await ListAsync(session.Id, new MediaQuery(Kind: MediaKind.File, Sources: MediaSources.Mentioned));

        images.Items.Select(item => item.Kind).Should().Equal(MediaKind.Image);
        outputs.Items.Select(item => item.Name).Should().Equal("w.txt");
        mentionedFiles.Items.Select(item => item.Name).Should().Equal("m.txt");
        mentionedFiles.Total.Should().Be(1);
    }

    [Fact]
    public async Task ListAsync_Should_MatchNameAndPathIgnoringCase_When_SearchIsGiven()
    {
        var session = await AddSessionAsync();
        Directory.CreateDirectory(Path.Combine(_root, "Reports"));
        await RegisterAsync(session.Id, 1, File(WriteFile(Path.Combine("Reports", "q1.csv"), "x"), MediaSources.Written));
        await RegisterAsync(session.Id, 2, File(WriteFile("Summary.md", "x"), MediaSources.Written));
        await RegisterAsync(session.Id, 3, File(WriteFile("other.txt", "x"), MediaSources.Written));

        var byPath = await ListAsync(session.Id, new MediaQuery(Search: "reports"));
        var byName = await ListAsync(session.Id, new MediaQuery(Search: "SUMMARY"));

        byPath.Items.Select(item => item.Name).Should().Equal("q1.csv");
        byName.Items.Select(item => item.Name).Should().Equal("Summary.md");
    }

    [Fact]
    public async Task ListAsync_Should_ReturnPageAroundItem_When_AroundIsGiven()
    {
        var session = await AddSessionAsync();
        var media = await RegisterFilesAsync(session.Id, 7);

        var withinFirstPage = await ListAsync(session.Id, new MediaQuery(Around: media[5].Id, Limit: 3));
        var deeper = await ListAsync(session.Id, new MediaQuery(Around: media[1].Id, Limit: 3));
        var next = await ListAsync(session.Id, new MediaQuery(Before: deeper.NextCursor, Limit: 3));
        var unknown = await ListAsync(session.Id, new MediaQuery(Around: Guid.NewGuid(), Limit: 3));

        withinFirstPage.Items.Select(item => item.EventSequence).Should().Equal(7, 6, 5);
        deeper.Items.Select(item => item.EventSequence).Should().Equal(7, 6, 5, 4, 3, 2);
        deeper.Total.Should().Be(7);
        next.Items.Select(item => item.EventSequence).Should().Equal(1);
        unknown.Items.Select(item => item.EventSequence).Should().Equal(7, 6, 5);
    }

    [Fact]
    public async Task ListAsync_Should_ReturnOnlyMediaOfTheSession_When_OtherSessionsHaveMedia()
    {
        var session = await AddSessionAsync();
        var other = await AddSessionAsync();
        var path = WriteFile("shared.txt", "x");
        await RegisterAsync(session.Id, 1, File(path, MediaSources.Written));
        await RegisterAsync(other.Id, 1, File(path, MediaSources.Written));

        (await ListAsync(session.Id)).Total.Should().Be(1);
        (await FindAsync(other.Id, (await ListAsync(session.Id)).Items.Single().Id)).Should().BeNull();
    }

    [Fact]
    public async Task BeginAsync_Should_AssignNextEventSequence_When_SessionHasEvents()
    {
        var session = await AddSessionAsync();
        await AddAsync(database => database.AgentEvents, StoreFactory.NewEvent(session.Id, "text"));
        await AddAsync(database => database.AgentEvents, StoreFactory.NewEvent(session.Id, "text"));
        var (database, registry) = Open();
        using (database)
        {
            var batch = await registry.BeginAsync(session.Id, CurrentCancellationToken);

            batch.NextEventSequence.Should().Be(3);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            TestDirectory.Delete(_root);
        }

        base.Dispose(disposing);
    }

    private static MediaCapture Image(MediaSources source, string name = "shot.png") =>
        new(MediaKind.Image, source, name, "image/png", Png);

    private static MediaCapture File(string path, MediaSources source, int? line = null) =>
        new(MediaKind.File, source, Path.GetFileName(path), Path: path, Line: line);

    private string WriteFile(string relativePath, string content)
    {
        var path = Path.Combine(_root, relativePath);
        System.IO.File.WriteAllText(path, content);
        return path;
    }

    private async Task<IReadOnlyList<MediaReference>> RegisterFilesAsync(Guid sessionId, int count)
    {
        List<MediaReference> media = [];
        for (var sequence = 1; sequence <= count; sequence++)
        {
            var path = WriteFile($"file-{sequence}.txt", "x");
            media.AddRange(await RegisterAsync(sessionId, sequence, File(path, MediaSources.Written)));
        }

        return media;
    }

    private async Task<IReadOnlyList<MediaReference>> RegisterAsync(Guid sessionId, long eventSequence, params MediaCapture[] captures)
    {
        var (database, registry) = Open();
        using (database)
        {
            return await registry.RegisterAsync(sessionId, eventSequence, captures, CurrentCancellationToken);
        }
    }

    private async Task<MediaPage> ListAsync(Guid sessionId, MediaQuery? query = null)
    {
        var (database, registry) = Open();
        using (database)
        {
            return await registry.ListAsync(sessionId, query ?? new MediaQuery(), CurrentCancellationToken);
        }
    }

    private async Task<SessionMedia?> FindAsync(Guid sessionId, Guid mediaId)
    {
        var (database, registry) = Open();
        using (database)
        {
            return await registry.FindAsync(sessionId, mediaId, CurrentCancellationToken);
        }
    }

    private (LaneforgeDatabase Database, SessionMediaRegistry Registry) Open()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IEventHandler<SessionMediaChanged>>(
            new DelegateEventHandler<SessionMediaChanged>(change =>
            {
                _changes.Add(change.Media);
                return ValueTask.CompletedTask;
            }));
        var events = new EventCollection();
        var database = CreateDatabase(services.BuildServiceProvider(), NullLogger<EventDispatcher>.Instance, events);
        return (database, new SessionMediaRegistry(database, _blobs, events, _time, NullLogger<SessionMediaRegistry>.Instance));
    }
}
