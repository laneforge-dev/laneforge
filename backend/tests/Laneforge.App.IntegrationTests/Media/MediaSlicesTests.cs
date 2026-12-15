using Laneforge.Agents.Models.Events;
using Laneforge.App.IntegrationTests.Fakes;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Media.Content;
using Laneforge.App.Media.List;
using Laneforge.App.Media.Models;
using Laneforge.App.Media.Open;
using Laneforge.App.Media.Reveal;
using Laneforge.App.Mediator;
using Laneforge.App.Blobs;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Media.Models;
using Laneforge.Testing.Files;
using Laneforge.Testing.Hosting;

namespace Laneforge.App.IntegrationTests.Media;

public sealed class MediaSlicesTests : IAsyncLifetime
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private readonly string _root = Directory.CreateTempSubdirectory("laneforge-media-").FullName;
    private readonly RecordingBlobStore _blobs = new();
    private readonly RecordingFileLauncher _launcher = new();
    private readonly AppHarness _harness;
    private AgentSessionRecord _session = null!;

    public MediaSlicesTests()
    {
        _harness = AppHarness.Create().WithoutAttachmentSweepJob().WithBlobStore(_blobs).WithFileLauncher(_launcher).Build();
    }

    public async ValueTask InitializeAsync()
    {
        await _harness.InitializeAsync();
        _session = await _harness.AddSessionAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _harness.DisposeAsync();
        TestDirectory.Delete(_root);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_pages_newest_first()
    {
        for (var sequence = 1; sequence <= 5; sequence++)
        {
            await AddAsync(File($"file-{sequence}.txt", sequence));
        }

        var first = await _harness.QueryAsync(List(limit: 2));
        var second = await _harness.QueryAsync(List(limit: 2, before: first.NextCursor));
        var third = await _harness.QueryAsync(List(limit: 2, before: second.NextCursor));

        first.Items.Select(item => item.EventSequence).Should().Equal(5, 4);
        second.Items.Select(item => item.EventSequence).Should().Equal(3, 2);
        third.Items.Select(item => item.EventSequence).Should().Equal(1);
        third.NextCursor.Should().BeNull();
        first.Total.Should().Be(5);
    }

    [Fact]
    public async Task List_filters_by_kind_sources_and_search()
    {
        var image = await AddAsync(Image("shot.png", 1, AgentMediaSources.Tool));
        var written = await AddAsync(File("Written.txt", 2, AgentMediaSources.Written));
        var mentioned = await AddAsync(File("mentioned.txt", 3, AgentMediaSources.Mentioned));

        (await _harness.QueryAsync(List(kind: AgentMediaKindContract.Image))).Items.Select(item => item.Id).Should().Equal(image.Id);
        (await _harness.QueryAsync(List(sources: ["written", "Generated"]))).Items.Select(item => item.Id).Should().Equal(written.Id);
        (await _harness.QueryAsync(List(sources: ["Mentioned", "Tool"]))).Items.Select(item => item.Id).Should().Equal(mentioned.Id, image.Id);
        (await _harness.QueryAsync(List(search: "WRITTEN"))).Items.Select(item => item.Id).Should().Equal(written.Id);
    }

    [Fact]
    public async Task List_returns_the_page_around_an_item()
    {
        List<SessionMediaRecord> media = [];
        for (var sequence = 1; sequence <= 7; sequence++)
        {
            media.Add(await AddAsync(File($"file-{sequence}.txt", sequence)));
        }

        var page = await _harness.QueryAsync(List(limit: 3, around: media[1].Id));

        page.Items.Select(item => item.EventSequence).Should().Equal(7, 6, 5, 4, 3, 2);
    }

    [Fact]
    public async Task List_maps_rows_to_contracts()
    {
        var file = await AddAsync(File("notes.md", 4, AgentMediaSources.Written | AgentMediaSources.Mentioned));
        var gone = await AddAsync(File("gone.md", 2), writeFile: false);

        var items = (await _harness.QueryAsync(List())).Items;

        items[0].Should().BeEquivalentTo(new
        {
            file.Id,
            SessionId = _session.Id,
            Kind = AgentMediaKindContract.File,
            Sources = new[] { AgentMediaSourceContract.Written, AgentMediaSourceContract.Mentioned },
            Name = "notes.md",
            file.Path,
            EventSequence = 4L,
            Missing = false
        });
        items[1].Id.Should().Be(gone.Id);
        items[1].Missing.Should().BeTrue();
    }

    [Fact]
    public async Task Invalid_list_queries_are_rejected()
    {
        var unknownSource = () => _harness.QueryAsync(List(sources: ["nope"]));
        var badCursor = () => _harness.QueryAsync(List(before: "nope"));
        var both = () => _harness.QueryAsync(List(before: "1_00000000000000000000000000000001", around: Guid.NewGuid()));
        var tooMany = () => _harness.QueryAsync(List(limit: 500));

        (await unknownSource.Should().ThrowAsync<ValidationException>()).Which.FieldErrors.Should().ContainKey("sources");
        (await badCursor.Should().ThrowAsync<ValidationException>()).Which.FieldErrors.Should().ContainKey("before");
        (await both.Should().ThrowAsync<ValidationException>()).Which.FieldErrors.Should().ContainKey("around");
        (await tooMany.Should().ThrowAsync<ValidationException>()).Which.FieldErrors.Should().ContainKey("limit");
    }

    [Fact]
    public async Task List_of_an_unknown_session_is_not_found()
    {
        var list = () => _harness.QueryAsync(new GetAgentMediaQuery(Guid.NewGuid(), null, [], null, null, null, null));

        (await list.Should().ThrowAsync<LaneforgeException>()).Which.Kind.Should().Be(LaneforgeErrorKind.NotFound);
    }

    [Fact]
    public async Task Image_content_comes_from_the_blob_store()
    {
        var image = await AddAsync(Image("shot.png", 1));

        var content = await _harness.QueryAsync(new GetAgentMediaContentQuery(_session.Id, image.Id));

        content.MediaType.Should().Be("image/png");
        content.Name.Should().Be("shot.png");
        await using (content.Content)
        {
            using var copy = new MemoryStream();
            await content.Content.CopyToAsync(copy, Token);
            copy.ToArray().Should().Equal(Png);
        }
    }

    [Fact]
    public async Task File_content_streams_from_disk()
    {
        var file = await AddAsync(File("notes.md", 1));

        var content = await _harness.QueryAsync(new GetAgentMediaContentQuery(_session.Id, file.Id));

        content.Content.Should().BeOfType<FileStream>();
        await using (content.Content)
        {
            (await new StreamReader(content.Content).ReadToEndAsync(Token)).Should().Be("content of notes.md");
        }
    }

    [Fact]
    public async Task Missing_file_is_reported()
    {
        var file = await AddAsync(File("gone.md", 1), writeFile: false);

        var content = () => _harness.QueryAsync(new GetAgentMediaContentQuery(_session.Id, file.Id));
        var open = () => _harness.SendAsync(new OpenAgentMediaCommand(_session.Id, file.Id));

        (await content.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.MediaFileMissing);
        (await open.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.MediaFileMissing);
        _launcher.Opened.Should().BeEmpty();
    }

    [Fact]
    public async Task Unknown_media_is_not_found()
    {
        var other = await _harness.AddSessionAsync();
        var foreign = await AddAsync(File("foreign.md", 1), session: other);

        var content = () => _harness.QueryAsync(new GetAgentMediaContentQuery(_session.Id, Guid.NewGuid()));
        var foreignContent = () => _harness.QueryAsync(new GetAgentMediaContentQuery(_session.Id, foreign.Id));
        var reveal = () => _harness.SendAsync(new RevealAgentMediaCommand(_session.Id, Guid.NewGuid()));

        (await content.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.MediaNotFound);
        (await foreignContent.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.MediaNotFound);
        (await reveal.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.MediaNotFound);
    }

    [Fact]
    public async Task Image_whose_blob_is_gone_is_not_found()
    {
        var image = Image("shot.png", 1);
        image.BlobId = BlobKeys.Compute("missing"u8);
        await AddAsync(image);

        var content = () => _harness.QueryAsync(new GetAgentMediaContentQuery(_session.Id, image.Id));

        (await content.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.MediaNotFound);
    }

    [Fact]
    public async Task Open_and_reveal_call_the_file_launcher()
    {
        var file = await AddAsync(File("notes.md", 1));

        await _harness.SendAsync(new OpenAgentMediaCommand(_session.Id, file.Id));
        await _harness.SendAsync(new RevealAgentMediaCommand(_session.Id, file.Id));

        _launcher.Opened.Should().Equal(file.Path);
        _launcher.Revealed.Should().Equal(file.Path);
    }

    private GetAgentMediaQuery List(
        AgentMediaKindContract? kind = null,
        IReadOnlyList<string>? sources = null,
        string? search = null,
        string? before = null,
        Guid? around = null,
        int? limit = null) =>
        new(_session.Id, kind, sources ?? [], search, before, around, limit);

    private async Task<SessionMediaRecord> AddAsync(SessionMediaRecord media, bool writeFile = true, AgentSessionRecord? session = null)
    {
        media.SessionId = (session ?? _session).Id;
        if (media.BlobId is null && writeFile)
        {
            await System.IO.File.WriteAllTextAsync(media.Path!, $"content of {media.Name}", Token);
        }
        else if (media.BlobId is { } key && key == BlobKeys.Compute(Png))
        {
            await _blobs.PutAsync(key, new MemoryStream(Png), Token);
        }

        await _harness.CommitAsync(work => work.Store.SessionMedia.Add(media));
        return media;
    }

    private SessionMediaRecord File(string name, long sequence, AgentMediaSources sources = AgentMediaSources.Written) => new()
    {
        Id = Guid.NewGuid(),
        Kind = AgentMediaKindContract.File,
        Sources = (int)sources,
        Name = name,
        MediaType = "text/markdown",
        Path = Path.Combine(_root, name),
        EventSequence = sequence,
        CreatedAt = _harness.Time.GetUtcNow(),
        UpdatedAt = _harness.Time.GetUtcNow()
    };

    private SessionMediaRecord Image(string name, long sequence, AgentMediaSources sources = AgentMediaSources.Generated) => new()
    {
        Id = Guid.NewGuid(),
        Kind = AgentMediaKindContract.Image,
        Sources = (int)sources,
        Name = name,
        MediaType = "image/png",
        SizeBytes = Png.Length,
        BlobId = BlobKeys.Compute(Png),
        EventSequence = sequence,
        CreatedAt = _harness.Time.GetUtcNow(),
        UpdatedAt = _harness.Time.GetUtcNow()
    };
}
