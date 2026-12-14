using System.Globalization;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Media.Models;
using Laneforge.App.Sessions.Models;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Contracts.Features.Media.Models;

namespace Laneforge.App.Media;

[ScopedService]
internal sealed class SessionMediaRegistry(ILaneforgeDirectories directories, TimeProvider time)
{
    public async Task<Guid> RegisterAsync(IUnitOfWork work, AgentSessionRecord session, AgentMediaCapture capture, long eventSequence, CancellationToken cancellationToken)
    {
        string? blobId = null;
        if (!capture.Content.IsEmpty)
        {
            blobId = Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture);
            Directory.CreateDirectory(directories.Blobs);
            await File.WriteAllBytesAsync(Path.Combine(directories.Blobs, blobId), capture.Content, cancellationToken);
        }

        var now = time.GetUtcNow();
        var record = new SessionMediaRecord
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            Kind = capture.Kind == AgentMediaKind.Image ? AgentMediaKindContract.Image : AgentMediaKindContract.File,
            Sources = (int)capture.Source,
            Name = capture.Name,
            MediaType = capture.MediaType ?? "application/octet-stream",
            SizeBytes = capture.Content.IsEmpty ? null : capture.Content.Length,
            BlobId = blobId,
            Path = capture.Path,
            Caption = capture.Caption,
            EventSequence = eventSequence,
            CreatedAt = now,
            UpdatedAt = now
        };
        work.Store.SessionMedia.Add(record);
        return record.Id;
    }
}
