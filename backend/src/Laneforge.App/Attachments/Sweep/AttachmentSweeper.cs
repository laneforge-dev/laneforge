using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments.Persistence;
using Laneforge.App.Blobs;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Persistence;

namespace Laneforge.App.Attachments.Sweep;

internal sealed class AttachmentSweeper(IUnitOfWorkFactory units, ILaneforgeStore store, AttachmentPaths paths, BlobSweeper blobs, TimeProvider timeProvider) : IJobService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan StagedRetention = TimeSpan.FromHours(24);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await RemoveStagedAsync(now - StagedRetention, cancellationToken);
        await RemoveSessionFoldersAsync(cancellationToken);
        RemoveUploads((now - BlobSweeper.UnreferencedRetention).UtcDateTime);
        await blobs.SweepAsync(cancellationToken);
    }

    private async Task RemoveStagedAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
    {
        await using var work = units.Begin();
        var expired = await work.Store.Attachments.StagedBefore(cutoff).ToListAsync(cancellationToken);
        if (expired.Count == 0)
        {
            return;
        }

        foreach (var row in expired)
        {
            work.Store.Attachments.Remove(row);
        }

        await work.CommitAsync(cancellationToken);
    }

    private async Task RemoveSessionFoldersAsync(CancellationToken cancellationToken)
    {
        if (!Directory.Exists(paths.Root))
        {
            return;
        }

        var active = new HashSet<Guid>();
        foreach (var session in await store.AgentSessions.Active().ToListAsync(cancellationToken))
        {
            active.Add(session.Id);
        }

        foreach (var folder in Directory.EnumerateDirectories(paths.Root))
        {
            if (Guid.TryParseExact(Path.GetFileName(folder), "N", out var sessionId) && !active.Contains(sessionId))
            {
                BlobFiles.TryDeleteDirectory(folder);
            }
        }
    }

    private void RemoveUploads(DateTime cutoff)
    {
        if (!Directory.Exists(paths.Uploads))
        {
            return;
        }

        foreach (var upload in new DirectoryInfo(paths.Uploads).EnumerateFiles())
        {
            if (upload.LastWriteTimeUtc < cutoff)
            {
                BlobFiles.TryDelete(upload.FullName);
            }
        }
    }
}
