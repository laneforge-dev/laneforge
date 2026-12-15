using System.Text;
using Laneforge.Git.Models.History;

namespace Laneforge.App.Workspaces.Lanes.Files;

internal sealed record LaneFileContent(string? Text, bool IsBinary, bool IsTooLarge, LaneFileStamp Stamp)
{
    public const int MaximumLength = 2 * 1024 * 1024;

    private const int BinaryProbeLength = 8000;

    public long SizeInBytes => (Text?.Length ?? 0) * 2L + 64;

    public static LaneFileContent FromGit(GitFileContent content) => content.Kind switch
    {
        GitFileContentKind.TooLarge => new LaneFileContent(null, false, true, default),
        GitFileContentKind.Binary => new LaneFileContent(null, true, false, default),
        _ => FromBytes(content.Content is null ? [] : content.Content.WrittenSpan, default)
    };

    public static LaneFileContent FromBytes(ReadOnlySpan<byte> bytes, LaneFileStamp stamp)
    {
        if (bytes.Length > MaximumLength)
        {
            return new LaneFileContent(null, false, true, stamp);
        }

        return bytes[..Math.Min(bytes.Length, BinaryProbeLength)].Contains((byte)0)
            ? new LaneFileContent(null, true, false, stamp)
            : new LaneFileContent(Encoding.UTF8.GetString(bytes), false, false, stamp);
    }

    public static LaneFileView Classify(LaneFileContent? original, LaneFileContent? modified)
    {
        var isTooLarge = original?.IsTooLarge == true || modified?.IsTooLarge == true;
        var isBinary = !isTooLarge && (original?.IsBinary == true || modified?.IsBinary == true);
        return isTooLarge || isBinary
            ? new LaneFileView(null, null, isBinary, isTooLarge)
            : new LaneFileView(original?.Text, modified?.Text, false, false);
    }
}
