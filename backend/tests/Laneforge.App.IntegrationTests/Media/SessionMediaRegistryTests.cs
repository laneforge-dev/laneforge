using System.Security.Cryptography;
using System.Text.Json;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.IntegrationTests.Fakes;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Media;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Events;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Media.Models;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Events;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Files;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Media;

public sealed class SessionMediaRegistryTests : IAsyncLifetime
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private readonly string _root = Directory.CreateTempSubdirectory("laneforge-media-").FullName;
    private readonly RecordingBlobStore _blobs = new();
    private readonly CountingBufferPool _pool = new();
    private readonly AppHarness _harness;

    public SessionMediaRegistryTests()
    {
        _harness = AppHarness.Create().WithoutAttachmentSweepJob().WithBlobStore(_blobs).WithBufferPool(_pool).Build();
    }

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public async ValueTask DisposeAsync()
    {
        await _harness.DisposeAsync();
        TestDirectory.Delete(_root);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Same_image_is_stored_once_and_its_sources_are_merged()
    {
        var session = await _harness.AddSessionAsync();

        var first = await RegisterAsync(session, 1, Image(AgentMediaSources.Tool));
        var second = await RegisterAsync(session, 3, Image(AgentMediaSources.Generated, "again.png"));

        second.Single().Id.Should().Be(first.Single().Id);
        _blobs.PutCount.Should().Be(1);
        _blobs.Keys.Should().Equal(Convert.ToHexStringLower(SHA256.HashData(Png)));
        var media = (await ListAsync(session.Id)).Items.Should().ContainSingle().Subject;
        media.Should().BeEquivalentTo(new
        {
            Kind = AgentMediaKindContract.Image,
            Sources = (int)(AgentMediaSources.Tool | AgentMediaSources.Generated),
            Name = "again.png",
            MediaType = "image/png",
            SizeBytes = (long?)Png.Length,
            BlobId = _blobs.Keys.Single(),
            EventSequence = 3L
        });
    }

    [Fact]
    public async Task File_keeps_one_row_per_path()
    {
        var session = await _harness.AddSessionAsync();
        var path = WriteFile("report.md", "hello");

        var first = await RegisterAsync(session, 2, File(path, AgentMediaSources.Mentioned, line: 4));
        var second = await RegisterAsync(session, 5, File(path, AgentMediaSources.Written));

        second.Single().Id.Should().Be(first.Single().Id);
        first.Single().Line.Should().Be(4);
        var media = (await ListAsync(session.Id)).Items.Should().ContainSingle().Subject;
        media.Should().BeEquivalentTo(new
        {
            Kind = AgentMediaKindContract.File,
            Sources = (int)(AgentMediaSources.Mentioned | AgentMediaSources.Written),
            Name = "report.md",
            MediaType = "text/markdown",
            SizeBytes = (long?)5,
            Path = path,
            EventSequence = 5L
        });
    }

    [Fact]
    public async Task Path_matches_ignoring_case_on_windows()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Paths are case-insensitive on Windows only.");
        var session = await _harness.AddSessionAsync();
        var path = WriteFile("Notes.txt", "x");

        await RegisterAsync(session, 1, File(path, AgentMediaSources.Written));
        await RegisterAsync(session, 2, File(path.ToUpperInvariant(), AgentMediaSources.Mentioned));

        (await ListAsync(session.Id)).Items.Should().ContainSingle()
            .Which.Sources.Should().Be((int)(AgentMediaSources.Written | AgentMediaSources.Mentioned));
    }

    [Fact]
    public async Task Event_sequence_keeps_the_latest_occurrence()
    {
        var session = await _harness.AddSessionAsync();
        var path = WriteFile("a.txt", "x");

        await RegisterAsync(session, 7, File(path, AgentMediaSources.Written));
        await RegisterAsync(session, 2, File(path, AgentMediaSources.Mentioned));

        (await ListAsync(session.Id)).Items.Single().EventSequence.Should().Be(7);
    }

    [Fact]
    public async Task Relative_paths_and_images_without_content_are_skipped()
    {
        var session = await _harness.AddSessionAsync();

        var references = await RegisterAsync(
            session,
            1,
            new AgentMediaCapture(AgentMediaKind.File, AgentMediaSources.Mentioned, "a.txt", null, ReadOnlyMemory<byte>.Empty, "relative/a.txt", null, null),
            new AgentMediaCapture(AgentMediaKind.Image, AgentMediaSources.Tool, "shot.png", "image/png", ReadOnlyMemory<byte>.Empty, null, null, null),
            new AgentMediaCapture(AgentMediaKind.Image, AgentMediaSources.Tool, "gone.png", "image/png", ReadOnlyMemory<byte>.Empty, Path.Combine(_root, "gone.png"), null, null));

        references.Should().BeEmpty();
        (await ListAsync(session.Id)).Total.Should().Be(0);
    }

    [Fact]
    public async Task File_holder_of_a_path_is_upgraded_to_an_image()
    {
        var session = await _harness.AddSessionAsync();
        var path = WriteFile("chart.png", "png");
        var file = (await RegisterAsync(session, 1, File(path, AgentMediaSources.Mentioned))).Single();

        var image = (await RegisterAsync(session, 2, Image(AgentMediaSources.Generated, "chart.png") with { Path = path })).Single();

        image.Id.Should().Be(file.Id);
        image.Kind.Should().Be(AgentMediaKindContract.Image);
        (await ListAsync(session.Id)).Items.Single().Should().BeEquivalentTo(new
        {
            Kind = AgentMediaKindContract.Image,
            Sources = (int)(AgentMediaSources.Mentioned | AgentMediaSources.Generated),
            Path = path,
            BlobId = _blobs.Keys.Single()
        });
    }

    [Fact]
    public async Task Image_read_from_a_path_is_stored_and_returns_its_buffer()
    {
        var session = await _harness.AddSessionAsync();
        var path = Path.Combine(_root, "shot.png");
        await System.IO.File.WriteAllBytesAsync(path, Png, Token);

        var references = await RegisterAsync(session, 1, new AgentMediaCapture(AgentMediaKind.Image, AgentMediaSources.Written, "", null, ReadOnlyMemory<byte>.Empty, path, null, null));

        references.Single().Should().BeEquivalentTo(new { Kind = AgentMediaKindContract.Image, Name = "shot.png", MediaType = "image/png", SizeBytes = (long?)Png.Length, Path = path });
        _blobs.Keys.Should().Equal(Convert.ToHexStringLower(SHA256.HashData(Png)));
        _pool.TotalRented.Should().BeGreaterThan(0);
        _pool.HaveNoOutstandingRentals();
    }

    [Fact]
    public async Task Media_updated_is_published_per_changed_row_after_commit()
    {
        var session = await _harness.AddSessionAsync();
        var path = WriteFile("c.txt", "x");

        await RegisterAsync(session, 1, File(path, AgentMediaSources.Written));
        await RegisterAsync(session, 1, File(path, AgentMediaSources.Written));
        await RegisterAsync(session, 2, File(path, AgentMediaSources.Written));
        await RegisterAsync(session, 3, Image(AgentMediaSources.Tool), File(WriteFile("d.txt", "y"), AgentMediaSources.Mentioned));

        var published = _harness.ClientEvents.Published<AgentMediaUpdatedEvent>();
        published.Select(change => change.Media.EventSequence).Should().Equal(1, 2, 3, 3);
        published.Should().AllSatisfy(change =>
        {
            change.SessionId.Should().Be(session.Id);
            change.LaneId.Should().Be(session.LaneId);
        });
    }

    [Fact]
    public async Task Rollback_writes_no_rows_and_publishes_nothing()
    {
        var session = await _harness.AddSessionAsync();
        var path = WriteFile("e.txt", "x");
        await using (var scope = _harness.Services.CreateAsyncScope())
        {
            var registry = scope.ServiceProvider.GetRequiredService<SessionMediaRegistry>();
            var prepared = await registry.PrepareAsync([File(path, AgentMediaSources.Written)], Token);
            await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
            var batch = await registry.BeginAsync(work, session, Token);
            batch.Register(1, prepared).Should().ContainSingle();
            batch.Complete();
        }

        (await ListAsync(session.Id)).Total.Should().Be(0);
        _harness.ClientEvents.Should().NotHavePublished<AgentMediaUpdatedEvent>();
    }

    [Fact]
    public async Task Io_error_skips_only_the_failing_capture()
    {
        var session = await _harness.AddSessionAsync();
        _blobs.FailPuts = true;

        var references = await RegisterAsync(session, 1, Image(AgentMediaSources.Tool), File(WriteFile("f.txt", "x"), AgentMediaSources.Written));

        references.Select(reference => reference.Name).Should().Equal("f.txt");
        (await ListAsync(session.Id)).Total.Should().Be(1);
    }

    [Fact]
    public async Task Begin_continues_after_the_last_event_sequence()
    {
        var session = await _harness.AddSessionAsync();
        var stored = Seed.Event(session.Id);
        stored.Sequence = 1;
        await _harness.CommitAsync(work => work.Store.AgentEvents.Add(stored));
        await using var scope = _harness.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();

        var batch = await scope.ServiceProvider.GetRequiredService<SessionMediaRegistry>().BeginAsync(work, session, Token);

        batch.NextEventSequence.Should().Be(2);
    }

    [Fact]
    public async Task Media_of_other_sessions_is_not_listed_or_found()
    {
        var session = await _harness.AddSessionAsync();
        var other = await _harness.AddSessionAsync();
        var path = WriteFile("shared.txt", "x");
        await RegisterAsync(session, 1, File(path, AgentMediaSources.Written));
        await RegisterAsync(other, 1, File(path, AgentMediaSources.Written));
        var mine = (await ListAsync(session.Id)).Items.Single();

        (await ListAsync(session.Id)).Total.Should().Be(1);
        await using var scope = _harness.Services.CreateAsyncScope();
        var registry = scope.ServiceProvider.GetRequiredService<SessionMediaRegistry>();
        var store = scope.ServiceProvider.GetRequiredService<ILaneforgeStore>();
        (await registry.FindAsync(store, other.Id, mine.Id, Token)).Should().BeNull();
        (await registry.FindAsync(store, session.Id, mine.Id, Token)).Should().NotBeNull();
    }

    [Fact]
    public async Task Stored_agent_event_payload_has_no_media_bytes()
    {
        var session = await _harness.AddSessionAsync();
        await using (var scope = _harness.Services.CreateAsyncScope())
        {
            await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
            var row = await work.Store.AgentSessions.FirstOrDefaultAsync(item => item.Id == session.Id, Token);
            await scope.ServiceProvider.GetRequiredService<AgentEventApplier>().ApplyAsync(work, row!, [new TextReceived("see", [Image(AgentMediaSources.Tool)])], null, false, Token);
            await work.CommitAsync(Token);
        }

        var stored = (await _harness.EventsAsync(session.Id)).Should().ContainSingle().Subject;

        stored.Payload.Should().NotContain(Convert.ToBase64String(Png));
        using var payload = JsonDocument.Parse(stored.Payload);
        var media = FindMedia(payload.RootElement);
        media.GetArrayLength().Should().Be(1);
        media[0].EnumerateObject().Select(property => property.Name).Should().NotContain(name => name.Equals("content", StringComparison.OrdinalIgnoreCase));
        (await ListAsync(session.Id)).Items.Should().ContainSingle().Which.EventSequence.Should().Be(stored.Sequence);
    }

    private static JsonElement FindMedia(JsonElement root)
    {
        foreach (var property in root.EnumerateObject())
        {
            if (property.Name.Equals("media", StringComparison.OrdinalIgnoreCase))
            {
                return property.Value;
            }
        }

        throw new InvalidOperationException("The payload has no media.");
    }

    private static AgentMediaCapture Image(AgentMediaSources source, string name = "shot.png") =>
        new(AgentMediaKind.Image, source, name, "image/png", Png, null, null, null);

    private static AgentMediaCapture File(string path, AgentMediaSources source, int? line = null) =>
        new(AgentMediaKind.File, source, Path.GetFileName(path), null, ReadOnlyMemory<byte>.Empty, path, null, line);

    private string WriteFile(string name, string content)
    {
        var path = Path.Combine(_root, name);
        System.IO.File.WriteAllText(path, content);
        return path;
    }

    private async Task<IReadOnlyList<MediaReference>> RegisterAsync(AgentSessionRecord session, long eventSequence, params AgentMediaCapture[] captures)
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        var registry = scope.ServiceProvider.GetRequiredService<SessionMediaRegistry>();
        var prepared = await registry.PrepareAsync(captures, Token);
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        var batch = await registry.BeginAsync(work, session, Token);
        var references = batch.Register(eventSequence, prepared);
        batch.Complete();
        await work.CommitAsync(Token);
        return references;
    }

    private async Task<MediaPage> ListAsync(Guid sessionId)
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<SessionMediaRegistry>()
            .ListAsync(scope.ServiceProvider.GetRequiredService<ILaneforgeStore>(), sessionId, new MediaQuery(), Token);
    }
}
