using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments.Persistence;
using Laneforge.App.Blobs;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Persistence;

namespace Laneforge.App.Attachments.Sweep;

internal sealed class AttachmentSweeper(
    IUnitOfWorkFactory units,
    ILaneforgeStore store,
    IStoreSqlReader sql,
    AttachmentPaths paths,
    BlobSweeper blobs,
    TimeProvider timeProvider) : IJobService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan StagedRetention = TimeSpan.FromHours(24);

    private const int FolderBatchSize = 500;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await RemoveUnreferencedAsync(now - StagedRetention, cancellationToken);
        var unreferencedCutoff = (now - BlobSweeper.UnreferencedRetention).UtcDateTime;
        await RemoveSessionFoldersAsync(unreferencedCutoff, cancellationToken);
        RemoveUploads(unreferencedCutoff);
        await blobs.SweepAsync(cancellationToken);
    }

    private async Task RemoveUnreferencedAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> candidates;
        do
        {
            candidates = await sql.QueryAsync(
                AttachmentQueries.UnreferencedBeforeSql,
                [new StoreParameter("@cutoff", cutoff), new StoreParameter("@take", AttachmentQueries.BatchSize)],
                static (ref row) => row.Get<Guid>(0),
                cancellationToken);
            if (candidates.Count == 0)
            {
                return;
            }

            await using var work = units.Begin();
            var linked = await work.Store.LinkedAnywhereAsync(candidates, cancellationToken);
            foreach (var row in await work.Store.InAsync(candidates, cancellationToken))
            {
                if (!linked.Contains(row.Id))
                {
                    work.Store.Attachments.Remove(row);
                }
            }

            await work.CommitAsync(cancellationToken);
        }
        while (candidates.Count == AttachmentQueries.BatchSize);
    }

    private async Task RemoveSessionFoldersAsync(DateTime cutoff, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(paths.Root))
        {
            return;
        }

        var folders = new Dictionary<Guid, string>();
        foreach (var folder in Directory.EnumerateDirectories(paths.Root))
        {
            if (Guid.TryParseExact(Path.GetFileName(folder), "N", out var sessionId) && Directory.GetLastWriteTimeUtc(folder) < cutoff)
            {
                folders[sessionId] = folder;
            }
        }

        var batch = new List<Guid>(FolderBatchSize);
        foreach (var sessionId in folders.Keys)
        {
            batch.Add(sessionId);
            if (batch.Count == FolderBatchSize)
            {
                await KeepActiveAsync(folders, batch, cancellationToken);
            }
        }

        await KeepActiveAsync(folders, batch, cancellationToken);
        foreach (var folder in folders.Values)
        {
            BlobFiles.TryDeleteDirectory(folder);
        }
    }

    private async Task KeepActiveAsync(Dictionary<Guid, string> folders, List<Guid> batch, CancellationToken cancellationToken)
    {
        if (batch.Count == 0)
        {
            return;
        }

        foreach (var session in await store.AgentSessions.Active().Where(session => batch.Contains(session.Id)).ToListAsync(cancellationToken))
        {
            folders.Remove(session.Id);
        }

        batch.Clear();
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
