using System.Security.Cryptography;
using Laneforge.Core.Abstraction.Blobs;
using Laneforge.Core.Attachments.Exceptions;
using Laneforge.Core.Attachments.Models;
using Laneforge.Core.Blobs;
using Laneforge.Core.Store.Options;

namespace Laneforge.Core.Attachments;

[SingletonService]
internal sealed class AttachmentStore(
    IBlobStore blobs,
    AttachmentRows rows,
    IOptions<StoreOptions> storeOptions,
    TimeProvider timeProvider)
{
    private const string UploadsFolder = ".uploads";
    private const int CopyBufferBytes = 81920;
    private const string NotFound = "An attachment was not found. Attach the file again.";

    public string Root { get; } = Path.Combine(
        Path.GetDirectoryName(Path.GetFullPath(storeOptions.Value.DatabasePath)) ?? Path.GetTempPath(),
        "attachments");

    private string UploadsRoot => Path.Combine(Root, UploadsFolder);

    public string SessionDirectory(Guid sessionId) => Path.Combine(Root, sessionId.ToString("N"));

    public string EnsureSessionDirectory(Guid sessionId) => Directory.CreateDirectory(SessionDirectory(sessionId)).FullName;

    public async Task<StagedAttachment> StageAsync(
        string? name,
        string? mediaType,
        Stream content,
        CancellationToken cancellationToken)
    {
        var fileName = AttachmentFileNames.Sanitize(name);
        var upload = Path.Combine(Directory.CreateDirectory(UploadsRoot).FullName, $"{Guid.NewGuid():N}.tmp");
        try
        {
            var (size, key) = await CopyLimitedAsync(content, upload, fileName, cancellationToken);
            if (size == 0)
            {
                throw new AttachmentRejectedException($"{fileName} is empty.");
            }

            await using (var stored = new FileStream(upload, FileMode.Open, FileAccess.Read, FileShare.Read, CopyBufferBytes, true))
            {
                await blobs.PutAsync(key, stored, cancellationToken);
            }

            var attachment = new StagedAttachment(
                Guid.NewGuid(),
                fileName,
                AttachmentMediaTypes.Resolve(mediaType, fileName),
                size,
                key);
            rows.Insert(attachment, timeProvider.GetUtcNow());
            return attachment;
        }
        finally
        {
            TryDeleteFile(upload);
        }
    }

    public Task<StagedAttachment?> FindStagedAsync(Guid attachmentId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(rows.FindStaged(attachmentId));
    }

    public Task<bool> DeleteStagedAsync(Guid attachmentId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(rows.DeleteStaged(attachmentId));
    }

    public Task<StoredAttachment?> FindAsync(Guid sessionId, Guid attachmentId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(rows.Find(sessionId, attachmentId) is { } row ? ToStored(sessionId, row) : null);
    }

    public async Task<AttachmentContent?> OpenAsync(Guid sessionId, Guid attachmentId, CancellationToken cancellationToken)
    {
        if (rows.Find(sessionId, attachmentId) is not { } row
            || await blobs.OpenReadAsync(row.BlobKey, cancellationToken) is not { } content)
        {
            return null;
        }

        return new AttachmentContent(ToStored(sessionId, row), content);
    }

    public async Task<IReadOnlyList<StagedAttachment>> ResolveStagedAsync(
        IReadOnlyList<Guid> attachmentIds,
        CancellationToken cancellationToken)
    {
        var distinct = attachmentIds.Distinct().ToArray();
        if (distinct.Length > AttachmentLimits.MaxFilesPerMessage)
        {
            throw new AttachmentRejectedException(
                $"A message can carry at most {AttachmentLimits.MaxFilesPerMessage} attachments.");
        }

        var attachments = new List<StagedAttachment>(distinct.Length);
        foreach (var id in distinct)
        {
            attachments.Add(await FindStagedAsync(id, cancellationToken) ?? throw new AttachmentRejectedException(NotFound));
        }

        if (attachments.Sum(attachment => attachment.SizeBytes) > AttachmentLimits.MaxMessageBytes)
        {
            throw new AttachmentRejectedException(
                $"Attachments of one message can be at most {AttachmentSizes.Format(AttachmentLimits.MaxMessageBytes)} in total.");
        }

        return attachments;
    }

    public async Task<IReadOnlyList<StoredAttachment>> CommitAsync(
        Guid sessionId,
        IReadOnlyList<StagedAttachment> staged,
        CancellationToken cancellationToken)
    {
        if (staged.Count == 0)
        {
            return [];
        }

        var committed = new List<StoredAttachment>(staged.Count);
        try
        {
            foreach (var attachment in staged)
            {
                committed.Add(await MaterializeAsync(sessionId, attachment, cancellationToken));
            }

            if (!rows.Commit(sessionId, [.. staged.Select(attachment => attachment.Id)], timeProvider.GetUtcNow()))
            {
                throw new AttachmentRejectedException(NotFound);
            }
        }
        catch
        {
            RemoveFolders(sessionId, staged.Select(attachment => attachment.Id));
            throw;
        }

        return committed;
    }

    public Task DeleteAsync(Guid sessionId, IEnumerable<Guid> attachmentIds, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Guid[] ids = [.. attachmentIds];
        rows.Delete(sessionId, ids);
        RemoveFolders(sessionId, ids);
        return Task.CompletedTask;
    }

    public void DeleteSession(Guid sessionId) => TryDeleteDirectory(SessionDirectory(sessionId));

    public Task SweepAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var now = timeProvider.GetUtcNow();
        rows.DeleteStagedBefore(now - AttachmentLimits.StagedRetention);
        if (!Directory.Exists(Root))
        {
            return Task.CompletedTask;
        }

        var sessions = rows.SessionIds();
        foreach (var folder in Directory.EnumerateDirectories(Root))
        {
            if (Guid.TryParseExact(Path.GetFileName(folder), "N", out var sessionId) && !sessions.Contains(sessionId))
            {
                TryDeleteDirectory(folder);
            }
        }

        if (Directory.Exists(UploadsRoot))
        {
            var cutoff = (now - BlobSweeper.UnreferencedRetention).UtcDateTime;
            foreach (var upload in new DirectoryInfo(UploadsRoot).EnumerateFiles())
            {
                if (upload.LastWriteTimeUtc < cutoff)
                {
                    TryDeleteFile(upload.FullName);
                }
            }
        }

        return Task.CompletedTask;
    }

    private async Task<StoredAttachment> MaterializeAsync(Guid sessionId, StagedAttachment attachment, CancellationToken cancellationToken)
    {
        await using var content = await blobs.OpenReadAsync(attachment.BlobKey, cancellationToken)
                                  ?? throw new AttachmentRejectedException(NotFound);
        var folder = Directory.CreateDirectory(AttachmentFolder(sessionId, attachment.Id)).FullName;
        var filePath = Path.Combine(folder, attachment.Name);
        await using (var target = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, CopyBufferBytes, true))
        {
            await content.CopyToAsync(target, CopyBufferBytes, cancellationToken);
        }

        return ToStored(sessionId, attachment);
    }

    private StoredAttachment ToStored(Guid sessionId, StagedAttachment row) =>
        new(row.Id, row.Name, row.MediaType, row.SizeBytes, Path.Combine(AttachmentFolder(sessionId, row.Id), row.Name));

    private string AttachmentFolder(Guid sessionId, Guid attachmentId) =>
        Path.Combine(SessionDirectory(sessionId), attachmentId.ToString("N"));

    private void RemoveFolders(Guid sessionId, IEnumerable<Guid> attachmentIds)
    {
        foreach (var attachmentId in attachmentIds)
        {
            TryDeleteDirectory(AttachmentFolder(sessionId, attachmentId));
        }
    }

    private static async Task<(long Size, string Key)> CopyLimitedAsync(
        Stream content,
        string filePath,
        string fileName,
        CancellationToken cancellationToken)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using var target = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, CopyBufferBytes, true);
        var buffer = new byte[CopyBufferBytes];
        long total = 0;
        int read;
        while ((read = await content.ReadAsync(buffer, cancellationToken)) > 0)
        {
            total += read;
            if (total > AttachmentLimits.MaxFileBytes)
            {
                throw new AttachmentRejectedException(
                    $"{fileName} is larger than {AttachmentSizes.Format(AttachmentLimits.MaxFileBytes)}, the limit for one file.");
            }

            hash.AppendData(buffer, 0, read);
            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        return (total, BlobKeys.FromHash(hash.GetHashAndReset()));
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static void TryDeleteDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}
