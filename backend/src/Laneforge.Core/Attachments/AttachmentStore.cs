using System.Text.Json;
using Laneforge.Core.Attachments.Exceptions;
using Laneforge.Core.Attachments.Models;
using Laneforge.Core.Store.Options;

namespace Laneforge.Core.Attachments;

[SingletonService]
internal sealed class AttachmentStore(IOptions<StoreOptions> storeOptions, TimeProvider timeProvider)
{
    private const string StagedFolder = "staged";
    private const int CopyBufferBytes = 81920;

    public string Root { get; } = Path.Combine(
        Path.GetDirectoryName(Path.GetFullPath(storeOptions.Value.DatabasePath)) ?? Path.GetTempPath(),
        "attachments");

    private string StagedRoot => Path.Combine(Root, StagedFolder);

    public string SessionDirectory(Guid sessionId) => Path.Combine(Root, sessionId.ToString("N"));

    public string EnsureSessionDirectory(Guid sessionId) => Directory.CreateDirectory(SessionDirectory(sessionId)).FullName;

    public async Task<StoredAttachment> StageAsync(
        string? name,
        string? mediaType,
        Stream content,
        CancellationToken cancellationToken)
    {
        var fileName = AttachmentFileNames.Sanitize(name);
        var id = Guid.NewGuid();
        var directory = Directory.CreateDirectory(Path.Combine(StagedRoot, id.ToString("N"))).FullName;
        var filePath = Path.Combine(directory, fileName);
        try
        {
            var size = await CopyLimitedAsync(content, filePath, fileName, cancellationToken);
            if (size == 0)
            {
                throw new AttachmentRejectedException($"{fileName} is empty.");
            }

            var metadata = new AttachmentMetadata(fileName, AttachmentMediaTypes.Resolve(mediaType, fileName), size);
            await File.WriteAllTextAsync(
                Path.Combine(directory, AttachmentFileNames.Metadata),
                JsonSerializer.Serialize(metadata, AttachmentJsonContext.Default.AttachmentMetadata),
                cancellationToken);
            return new StoredAttachment(id, metadata.Name, metadata.MediaType, metadata.SizeBytes, filePath);
        }
        catch
        {
            TryDeleteDirectory(directory);
            throw;
        }
    }

    public StoredAttachment? FindStaged(Guid attachmentId) => Read(Path.Combine(StagedRoot, attachmentId.ToString("N")), attachmentId);

    public bool DeleteStaged(Guid attachmentId) => TryDeleteDirectory(Path.Combine(StagedRoot, attachmentId.ToString("N")));

    public StoredAttachment? Find(Guid sessionId, Guid attachmentId) =>
        Read(Path.Combine(SessionDirectory(sessionId), attachmentId.ToString("N")), attachmentId);

    public IReadOnlyList<StoredAttachment> ResolveStaged(IReadOnlyList<Guid> attachmentIds)
    {
        var distinct = attachmentIds.Distinct().ToArray();
        if (distinct.Length > AttachmentLimits.MaxFilesPerMessage)
        {
            throw new AttachmentRejectedException(
                $"A message can carry at most {AttachmentLimits.MaxFilesPerMessage} attachments.");
        }

        StoredAttachment[] attachments =
        [
            .. distinct.Select(id => FindStaged(id)
                                     ?? throw new AttachmentRejectedException("An attachment was not found. Attach the file again."))
        ];
        if (attachments.Sum(attachment => attachment.SizeBytes) > AttachmentLimits.MaxMessageBytes)
        {
            throw new AttachmentRejectedException(
                $"Attachments of one message can be at most {AttachmentSizes.Format(AttachmentLimits.MaxMessageBytes)} in total.");
        }

        return attachments;
    }

    public IReadOnlyList<StoredAttachment> Commit(Guid sessionId, IReadOnlyList<StoredAttachment> staged)
    {
        var sessionDirectory = EnsureSessionDirectory(sessionId);
        var committed = new List<StoredAttachment>(staged.Count);
        foreach (var attachment in staged)
        {
            var target = Path.Combine(sessionDirectory, attachment.Id.ToString("N"));
            Directory.Move(Path.Combine(StagedRoot, attachment.Id.ToString("N")), target);
            committed.Add(attachment with { FilePath = Path.Combine(target, attachment.Name) });
        }

        return committed;
    }

    public void Delete(Guid sessionId, IEnumerable<Guid> attachmentIds)
    {
        foreach (var attachmentId in attachmentIds)
        {
            TryDeleteDirectory(Path.Combine(SessionDirectory(sessionId), attachmentId.ToString("N")));
        }
    }

    public void DeleteSession(Guid sessionId) => TryDeleteDirectory(SessionDirectory(sessionId));

    public void Sweep(IReadOnlySet<Guid> existingSessionIds)
    {
        if (!Directory.Exists(Root))
        {
            return;
        }

        var cutoff = timeProvider.GetUtcNow().UtcDateTime - AttachmentLimits.StagedRetention;
        if (Directory.Exists(StagedRoot))
        {
            foreach (var staged in Directory.EnumerateDirectories(StagedRoot))
            {
                if (Directory.GetLastWriteTimeUtc(staged) < cutoff)
                {
                    TryDeleteDirectory(staged);
                }
            }
        }

        foreach (var session in Directory.EnumerateDirectories(Root))
        {
            if (Guid.TryParseExact(Path.GetFileName(session), "N", out var sessionId) && !existingSessionIds.Contains(sessionId))
            {
                TryDeleteDirectory(session);
            }
        }
    }

    private static StoredAttachment? Read(string directory, Guid attachmentId)
    {
        var metadataPath = Path.Combine(directory, AttachmentFileNames.Metadata);
        if (!File.Exists(metadataPath))
        {
            return null;
        }

        try
        {
            var metadata = JsonSerializer.Deserialize(File.ReadAllText(metadataPath), AttachmentJsonContext.Default.AttachmentMetadata);
            var filePath = metadata is null ? null : Path.Combine(directory, metadata.Name);
            return metadata is null || !File.Exists(filePath)
                ? null
                : new StoredAttachment(attachmentId, metadata.Name, metadata.MediaType, metadata.SizeBytes, filePath);
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static async Task<long> CopyLimitedAsync(Stream content, string filePath, string fileName, CancellationToken cancellationToken)
    {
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

            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        return total;
    }

    private static bool TryDeleteDirectory(string directory)
    {
        try
        {
            if (!Directory.Exists(directory))
            {
                return false;
            }

            Directory.Delete(directory, true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
