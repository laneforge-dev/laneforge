using System.Globalization;
using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.App.Attachments;

[SingletonService]
internal sealed class AttachmentPaths(ILaneforgeDirectories directories)
{
    private const string UploadsFolder = ".uploads";

    public string Root => directories.Attachments;

    public string Uploads => Path.Combine(directories.Attachments, UploadsFolder);

    public string Session(Guid sessionId) => Path.Combine(directories.Attachments, sessionId.ToString("N", CultureInfo.InvariantCulture));

    public string Folder(Guid sessionId, Guid attachmentId) => Path.Combine(Session(sessionId), attachmentId.ToString("N", CultureInfo.InvariantCulture));

    public string File(Guid sessionId, Guid attachmentId, string name) => Path.Combine(Folder(sessionId, attachmentId), name);
}
