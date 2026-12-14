namespace Laneforge.Agents.Common.Attachments;

internal static class AttachmentMediaTypes
{
    public const string Pdf = "application/pdf";

    public static IReadOnlyList<string> NativeImages { get; } = ["image/png", "image/jpeg", "image/gif", "image/webp"];

    public static bool IsNativeImage(string mediaType)
    {
        foreach (var image in NativeImages)
        {
            if (string.Equals(image, mediaType, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsPdf(string mediaType) => string.Equals(mediaType, Pdf, StringComparison.OrdinalIgnoreCase);
}
