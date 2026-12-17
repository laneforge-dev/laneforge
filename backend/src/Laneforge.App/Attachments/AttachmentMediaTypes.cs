namespace Laneforge.App.Attachments;

internal static class AttachmentMediaTypes
{
    public const string Pdf = "application/pdf";
    public const string Unknown = "application/octet-stream";

    private static readonly HashSet<string> NativeImages = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png",
        "image/jpeg",
        "image/gif",
        "image/webp"
    };

    private static readonly Dictionary<string, string> ByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".pdf"] = Pdf
    };

    public static bool IsNativeImage(string mediaType) => NativeImages.Contains(mediaType);

    public static bool IsPdf(string mediaType) => string.Equals(mediaType, Pdf, StringComparison.OrdinalIgnoreCase);

    public static string Resolve(string? mediaType, string fileName)
    {
        var span = mediaType.AsSpan();
        var separator = span.IndexOf(';');
        var declared = (separator >= 0 ? span[..separator] : span).Trim();
        if (!declared.IsEmpty && !declared.Equals(Unknown, StringComparison.OrdinalIgnoreCase))
        {
            return declared.ToString().ToLowerInvariant();
        }

        return ByExtension.GetValueOrDefault(Path.GetExtension(fileName), Unknown);
    }
}
