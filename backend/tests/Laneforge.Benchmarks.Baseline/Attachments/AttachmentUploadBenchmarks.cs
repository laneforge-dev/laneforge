using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Core.Attachments;
using Laneforge.Host.Features.Attachments.Endpoints.UploadAttachment;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Baseline.Attachments;

[Scenario("UploadAttachmentCommandHandler (via IMediator) -> AttachmentStore.StageAsync, then AttachmentStore.ResolveStagedAsync + CommitAsync")]
public class AttachmentUploadBenchmarks : BenchmarkBase
{
    private OldHost _host = null!;
    private Guid _sessionId;
    private byte[] _content = [];
    private long _upload;

    [Params("100KB", "5MB", "50MB")]
    public string Size { get; set; } = "100KB";

    [GlobalSetup]
    public void Setup()
    {
        _host = OldHost.Start();
        _sessionId = _host.AddObservedClaudeSession("ext-upload", Path.Combine(_host.RootPath, "repo")).Id;
        _content = new byte[UploadSizes.Bytes(Size)];
        new Random(89).NextBytes(_content);
    }

    [GlobalCleanup]
    public void Cleanup() => _host.Dispose();

    [IterationSetup]
    public void MakeUnique() => BitConverter.TryWriteBytes(_content, ++_upload);

    [IterationCleanup]
    public void ClearFiles()
    {
        DeleteDirectory(Path.Combine(_host.RootPath, "attachments"));
        DeleteDirectory(Path.Combine(_host.RootPath, "blobs"));
    }

    [Benchmark]
    public Task UploadAndCommit() =>
        _host.InScopeAsync(async services =>
        {
            using var content = new MemoryStream(_content, false);
            var staged = await services.GetRequiredService<IMediator>()
                .Send(new UploadAttachmentCommand("report.pdf", "application/pdf", content), CancellationToken.None);
            var store = services.GetRequiredService<AttachmentStore>();
            var resolved = await store.ResolveStagedAsync([staged.Id], CancellationToken.None);
            await store.CommitAsync(_sessionId, resolved, CancellationToken.None);
            return resolved.Count;
        });

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, true);
        }
    }
}
