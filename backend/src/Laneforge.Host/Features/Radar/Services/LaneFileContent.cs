namespace Laneforge.Host.Features.Radar.Services;

internal static class LaneFileContent
{
    private const int MaximumLength = 2 * 1024 * 1024;
    private const int BinaryProbeLength = 8000;

    public static (string? Original, string? Modified, bool IsBinary, bool IsTooLarge) Classify(string? original, string? modified)
    {
        var isTooLarge = original?.Length > MaximumLength || modified?.Length > MaximumLength;
        var isBinary = !isTooLarge && (IsBinary(original) || IsBinary(modified));
        return isTooLarge || isBinary ? (null, null, isBinary, isTooLarge) : (original, modified, false, false);
    }

    private static bool IsBinary(string? content) =>
        content is not null && content.AsSpan(0, Math.Min(content.Length, BinaryProbeLength)).Contains('\0');
}
