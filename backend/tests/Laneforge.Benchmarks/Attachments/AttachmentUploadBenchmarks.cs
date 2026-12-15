using BenchmarkDotNet.Attributes;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments;
using Laneforge.App.Attachments.Upload;
using Laneforge.Benchmarks.App;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Attachments;

[Scenario(
    "Attachment upload",
    "UploadAttachmentCommand -> AttachmentStore.StageAsync, then AttachmentStore.CommitAsync in one unit of work",
    89,
    "69/89-e-settings-attachments",
    "stage + commit of one file with unique content per invocation (100 KB, 5 MB, 50 MB), attachment and blob folders cleared after each iteration")]
public class AttachmentUploadBenchmarks : BenchmarkBase
{
    private SessionBenchmarkWorld _world = null!;
    private ILaneforgeDirectories _directories = null!;
    private Guid _sessionId;
    private byte[] _content = [];
    private long _upload;

    [Params("100KB", "5MB", "50MB")]
    public string Size { get; set; } = "100KB";

    [GlobalSetup]
    public void Setup()
    {
        _world = SessionBenchmarkWorld.Create(FakeAgent.Exclusive());
        _directories = _world.Harness.Services.GetRequiredService<ILaneforgeDirectories>();
        _sessionId = _world.AddSession(AgentSessionKindContract.Managed, "ext-upload").Id;
        _content = new byte[UploadSizes.Bytes(Size)];
        new Random(89).NextBytes(_content);
    }

    [GlobalCleanup]
    public void Cleanup() => _world.Dispose();

    [IterationSetup]
    public void MakeUnique() => BitConverter.TryWriteBytes(_content, ++_upload);

    [IterationCleanup]
    public void ClearFiles()
    {
        DeleteDirectory(_directories.Attachments);
        DeleteDirectory(_directories.Blobs);
    }

    [Benchmark]
    public async Task UploadAndCommit()
    {
        await using var scope = _world.Harness.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        using var content = new MemoryStream(_content, false);
        var staged = await services.GetRequiredService<IMediator>()
            .Send(new UploadAttachmentCommand("report.pdf", "application/pdf", _content.Length, content), CancellationToken.None);
        await using var work = services.GetRequiredService<IUnitOfWorkFactory>().Begin();
        await services.GetRequiredService<AttachmentStore>().CommitAsync(work, _sessionId, [staged.Id], CancellationToken.None);
        await work.CommitAsync(CancellationToken.None);
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, true);
        }
    }
}
