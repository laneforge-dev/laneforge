using Laneforge.Core.Media.Models;

namespace Laneforge.Core.Agents.Media;

internal static class InlineMediaImages
{
    public static MediaCapture? FromBase64(string? data, string? mediaType, string? nameHint, int index, MediaSources source = MediaSources.Tool)
    {
        if (data is not { Length: > 0 })
        {
            return null;
        }

        byte[] content;
        try
        {
            content = Convert.FromBase64String(data);
        }
        catch (FormatException)
        {
            return null;
        }

        if (content.Length == 0)
        {
            return null;
        }

        var type = mediaType is { Length: > 0 } ? mediaType : MediaFileTypes.Sniff(content) ?? "image/png";
        return new MediaCapture(MediaKind.Image, source, Name(nameHint, type, index), type, content);
    }

    public static MediaCapture? FromDataUrl(string? url, string? nameHint, int index, MediaSources source = MediaSources.Tool)
    {
        const string base64Marker = ";base64,";
        if (url is null || !url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var marker = url.IndexOf(base64Marker, StringComparison.OrdinalIgnoreCase);
        if (marker < 0)
        {
            return null;
        }

        var mediaType = url["data:".Length..marker];
        return mediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
            ? FromBase64(url[(marker + base64Marker.Length)..], mediaType, nameHint, index, source)
            : null;
    }

    public static string Name(string? nameHint, string? mediaType, int index)
    {
        if (nameHint is { Length: > 0 } && Path.GetFileName(nameHint) is { Length: > 0 } fileName)
        {
            return index <= 1 ? fileName : $"{Path.GetFileNameWithoutExtension(fileName)}-{index}{Path.GetExtension(fileName)}";
        }

        var extension = MediaFileTypes.Extension(mediaType);
        return index <= 1 ? $"image{extension}" : $"image-{index}{extension}";
    }
}
