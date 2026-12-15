using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Media;
using Laneforge.App.Sessions.Models;
using Laneforge.Benchmarks.App;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Media;

[Scenario(
    "Media registration",
    "SessionMediaRegistry.PrepareAsync per event, then BeginAsync + SessionMediaBatch.Register per event + Complete in one unit of work",
    89,
    "69/89-e-settings-attachments",
    "events with one 100 KB PNG each (unique content per invocation), registered for one running session, blob folder cleared after each iteration")]
public class MediaRegistrationBenchmarks : BenchmarkBase
{
    private const int ImageBytes = 100 * 1024;

    private SessionBenchmarkWorld _world = null!;
    private ILaneforgeDirectories _directories = null!;
    private AgentSessionRecord _session = null!;
    private AgentMediaCapture[] _captures = [];
    private byte[][] _images = [];
    private long _invocation;

    [Params(1, 64)]
    public int Events { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _world = SessionBenchmarkWorld.Create(FakeAgent.Exclusive());
        _directories = _world.Harness.Services.GetRequiredService<ILaneforgeDirectories>();
        _session = _world.AddSession(AgentSessionKindContract.Managed, "ext-media");
        var random = new Random(89);
        _images = new byte[Events][];
        _captures = new AgentMediaCapture[Events];
        for (var index = 0; index < Events; index++)
        {
            _images[index] = PngBytes.Create(random, ImageBytes);
            _captures[index] = new AgentMediaCapture(AgentMediaKind.Image, AgentMediaSources.Tool, $"screenshot-{index}.png", "image/png", _images[index], null, null, null);
        }
    }

    [GlobalCleanup]
    public void Cleanup() => _world.Dispose();

    [IterationSetup]
    public void MakeUnique()
    {
        _invocation++;
        foreach (var image in _images)
        {
            BitConverter.TryWriteBytes(image.AsSpan(PngBytes.HeaderLength), _invocation);
        }
    }

    [IterationCleanup]
    public void ClearBlobs()
    {
        if (Directory.Exists(_directories.Blobs))
        {
            Directory.Delete(_directories.Blobs, true);
        }
    }

    [Benchmark]
    public async Task RegisterMedia()
    {
        await using var scope = _world.Harness.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var registry = services.GetRequiredService<SessionMediaRegistry>();
        var prepared = new IReadOnlyList<PreparedMediaCapture>[_captures.Length];
        for (var index = 0; index < _captures.Length; index++)
        {
            prepared[index] = await registry.PrepareAsync([_captures[index]], CancellationToken.None);
        }

        await using var work = services.GetRequiredService<IUnitOfWorkFactory>().Begin();
        var batch = await registry.BeginAsync(work, _session, CancellationToken.None);
        for (var index = 0; index < prepared.Length; index++)
        {
            batch.Register(batch.NextEventSequence + index, prepared[index]);
        }

        batch.Complete();
        await work.CommitAsync(CancellationToken.None);
    }
}
