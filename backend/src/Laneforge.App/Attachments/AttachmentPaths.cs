using System.Globalization;
using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.App.Attachments;

[SingletonService]
internal sealed class AttachmentPaths(ILaneforgeDirectories directories)
{
    public string SessionFolder(Guid sessionId) => Path.Combine(directories.Attachments, sessionId.ToString("N", CultureInfo.InvariantCulture));

    public string StagedFile(string blobKey) => Path.Combine(directories.Blobs, blobKey);

    public string AttachmentFolder(Guid sessionId, Guid attachmentId) =>
        Path.Combine(SessionFolder(sessionId), attachmentId.ToString("N", CultureInfo.InvariantCulture));
}
