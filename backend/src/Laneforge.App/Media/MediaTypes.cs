namespace Laneforge.App.Media;

internal static class MediaTypes
{
    public const string Unknown = "application/octet-stream";

    private const string ImagePrefix = "image/";

    private static readonly Dictionary<string, string> ByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".bmp"] = "image/bmp",
        [".svg"] = "image/svg+xml",
        [".ico"] = "image/x-icon",
        [".tif"] = "image/tiff",
        [".tiff"] = "image/tiff",
        [".avif"] = "image/avif",
        [".heic"] = "image/heic",
        [".pdf"] = "application/pdf",
        [".txt"] = "text/plain",
        [".log"] = "text/plain",
        [".md"] = "text/markdown",
        [".csv"] = "text/csv",
        [".html"] = "text/html",
        [".htm"] = "text/html",
        [".css"] = "text/css",
        [".xml"] = "application/xml",
        [".json"] = "application/json",
        [".yaml"] = "application/yaml",
        [".yml"] = "application/yaml",
        [".js"] = "text/javascript",
        [".ts"] = "text/plain",
        [".tsx"] = "text/plain",
        [".jsx"] = "text/javascript",
        [".py"] = "text/x-python",
        [".cs"] = "text/plain",
        [".go"] = "text/plain",
        [".rs"] = "text/plain",
        [".sh"] = "application/x-sh",
        [".toml"] = "application/toml",
        [".ini"] = "text/plain",
        [".sql"] = "application/sql",
        [".zip"] = "application/zip",
        [".mp3"] = "audio/mpeg",
        [".wav"] = "audio/wav",
        [".mp4"] = "video/mp4",
        [".mov"] = "video/quicktime",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation"
    };

    public static string ForFile(string? declared, string fileName) =>
        Declared(declared) ?? ByExtension.GetValueOrDefault(Path.GetExtension(fileName), Unknown);

    public static string ForImage(string? declared, string fileName, ReadOnlySpan<byte> content)
    {
        if (Sniff(content) is { } sniffed)
        {
            return sniffed;
        }

        if (Declared(declared) is { } image && image.StartsWith(ImagePrefix, StringComparison.Ordinal))
        {
            return image;
        }

        return ByExtension.TryGetValue(Path.GetExtension(fileName), out var byName) && byName.StartsWith(ImagePrefix, StringComparison.Ordinal)
            ? byName
            : Unknown;
    }

    private static string? Declared(string? mediaType)
    {
        var declared = mediaType?.Split(';', 2)[0].Trim().ToLowerInvariant();
        return string.IsNullOrEmpty(declared) || declared == Unknown ? null : declared;
    }

    private static string? Sniff(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return "image/png";
        }

        if (content.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return "image/jpeg";
        }

        if (content.StartsWith("GIF87a"u8) || content.StartsWith("GIF89a"u8))
        {
            return "image/gif";
        }

        if (content.Length >= 12 && content.StartsWith("RIFF"u8) && content[8..12].SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }

        return content.StartsWith("BM"u8) && content.Length >= 14 ? "image/bmp" : null;
    }
}
