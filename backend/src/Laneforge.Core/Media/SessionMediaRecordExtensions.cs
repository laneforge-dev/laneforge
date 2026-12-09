using Laneforge.Core.Media.Models;

namespace Laneforge.Core.Media;

internal static class SessionMediaRecordExtensions
{
    private const string ImageText = "image";
    private const string FileText = "file";

    public static string ToText(this MediaKind kind) => kind == MediaKind.Image ? ImageText : FileText;

    extension(SessionMediaRecord record)
    {
        public MediaKind MediaKind => record.Kind == ImageText ? MediaKind.Image : MediaKind.File;

        public SessionMedia ToModel() =>
            new(
                record.Id,
                record.SessionId,
                record.MediaKind,
                (MediaSources)record.Sources,
                record.Name,
                record.MediaType,
                record.SizeBytes,
                record.BlobKey,
                record.Path,
                record.Caption,
                record.EventSequence,
                record.CreatedAt,
                record.UpdatedAt);

        public MediaReference ToReference(int? line, string? caption) =>
            new(
                record.Id,
                record.MediaKind,
                (MediaSources)record.Sources,
                record.Name,
                record.MediaType,
                record.SizeBytes,
                record.Path,
                caption ?? record.Caption,
                line);
    }
}
