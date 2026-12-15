using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Core.Media;
using Laneforge.Core.Media.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Baseline.Media;

[Scenario("SessionMediaRegistry.RegisterAsync per event (prepare + register + SaveChangesAsync per event)")]
public class MediaRegistrationBenchmarks : BenchmarkBase
{
    private const int ImageBytes = 100 * 1024;

    private OldHost _host = null!;
    private Guid _sessionId;
    private MediaCapture[] _captures = [];
    private byte[][] _images = [];
    private long _invocation;
    private long _sequence;

    [Params(1, 64)]
    public int Events { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _host = OldHost.Start();
        _sessionId = _host.AddObservedClaudeSession("ext-media", Path.Combine(_host.RootPath, "repo")).Id;
        var random = new Random(89);
        _images = new byte[Events][];
        _captures = new MediaCapture[Events];
        for (var index = 0; index < Events; index++)
        {
            _images[index] = PngBytes.Create(random, ImageBytes);
            _captures[index] = new MediaCapture(MediaKind.Image, MediaSources.Tool, $"screenshot-{index}.png", "image/png", _images[index]);
        }
    }

    [GlobalCleanup]
    public void Cleanup() => _host.Dispose();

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
        var blobs = Path.Combine(_host.RootPath, "blobs");
        if (Directory.Exists(blobs))
        {
            Directory.Delete(blobs, true);
        }
    }

    [Benchmark]
    public async Task RegisterMedia()
    {
        foreach (var capture in _captures)
        {
            var sequence = ++_sequence;
            await _host.InScopeAsync(services =>
                services.GetRequiredService<SessionMediaRegistry>().RegisterAsync(_sessionId, sequence, [capture], CancellationToken.None));
        }
    }
}
