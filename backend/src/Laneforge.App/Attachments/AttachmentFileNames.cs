using System.Buffers;

namespace Laneforge.App.Attachments;

internal static class AttachmentFileNames
{
    private const string Fallback = "attachment";
    private const int MaxKeptExtension = 16;

    private static readonly SearchValues<char> Invalid = SearchValues.Create([.. Path.GetInvalidFileNameChars(), '/', '\\', ':', '*', '?', '"', '<', '>', '|']);

    public static string Sanitize(string? name)
    {
        var source = name ?? string.Empty;
        var start = source.AsSpan().LastIndexOfAny('/', '\\') + 1;
        var replaced = string.Create(source.Length - start, (source, start), static (target, state) =>
        {
            var segment = state.source.AsSpan(state.start);
            for (var index = 0; index < segment.Length; index++)
            {
                var character = segment[index];
                target[index] = Invalid.Contains(character) || char.IsControl(character) ? '_' : character;
            }
        });

        var trimmed = replaced.AsSpan().Trim().TrimStart('.').TrimEnd(". ");
        var cleaned = trimmed.Length == 0 ? Fallback : trimmed.Length == replaced.Length ? replaced : trimmed.ToString();
        if (cleaned.Length > AttachmentLimits.MaxNameLength)
        {
            var extension = Path.GetExtension(cleaned);
            var keep = extension.Length < MaxKeptExtension ? extension : string.Empty;
            cleaned = string.Concat(cleaned.AsSpan(0, AttachmentLimits.MaxNameLength - keep.Length), keep);
        }

        return cleaned;
    }
}
