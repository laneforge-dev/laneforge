namespace Laneforge.Git.GitHub;

internal static class GitHubUrls
{
    private static ReadOnlySpan<byte> Https => "https://"u8;

    private static ReadOnlySpan<byte> PullSegment => "/pull/"u8;

    public static string? LastUrl(ReadOnlySpan<byte> output)
    {
        ReadOnlySpan<byte> last = default;
        foreach (var range in output.Split((byte)'\n'))
        {
            var line = GitText.TrimLine(output[range]);
            if (line.StartsWith(Https))
            {
                last = line;
            }
        }

        return last.IsEmpty ? null : GitText.Decode(last);
    }

    public static int? NumberFromUrl(string url)
    {
        var index = url.LastIndexOf("/pull/", StringComparison.Ordinal);
        if (index < 0)
        {
            return null;
        }

        var start = index + PullSegment.Length;
        var end = start;
        while (end < url.Length && char.IsAsciiDigit(url[end]))
        {
            end++;
        }

        return end > start && int.TryParse(url.AsSpan(start, end - start), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }
}
