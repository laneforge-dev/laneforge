using System.Text;

namespace Laneforge.Core.Attachments;

internal static class AttachmentFileNames
{
    public const string Metadata = "laneforge-attachment.json";

    private const string Fallback = "attachment";

    private static readonly HashSet<char> Invalid =
    [
        .. Path.GetInvalidFileNameChars(),
        '/', '\\', ':', '*', '?', '"', '<', '>', '|'
    ];

    public static string Sanitize(string? name)
    {
        var builder = new StringBuilder();
        foreach (var character in LastSegment(name ?? string.Empty))
        {
            builder.Append(Invalid.Contains(character) || char.IsControl(character) ? '_' : character);
        }

        var cleaned = builder.ToString().Trim().TrimStart('.').TrimEnd('.', ' ');
        if (cleaned.Length == 0)
        {
            cleaned = Fallback;
        }

        if (cleaned.Length > AttachmentLimits.MaxNameLength)
        {
            var extension = Path.GetExtension(cleaned);
            var keep = extension.Length < 16 ? extension : string.Empty;
            cleaned = cleaned[..(AttachmentLimits.MaxNameLength - keep.Length)] + keep;
        }

        return string.Equals(cleaned, Metadata, StringComparison.OrdinalIgnoreCase) ? $"_{cleaned}" : cleaned;
    }

    private static string LastSegment(string name) => name[(name.LastIndexOfAny(['/', '\\']) + 1)..];
}
