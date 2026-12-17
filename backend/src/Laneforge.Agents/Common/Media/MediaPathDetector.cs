using System.Globalization;
using System.Text.RegularExpressions;

namespace Laneforge.Agents.Common.Media;

internal static partial class MediaPathDetector
{
    private static readonly char[] TrailingPunctuation = ['.', ',', ';', ':', '!', '?', '\'', '"'];

    public static IReadOnlyList<MediaPathMention> Detect(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var masked = text.ToCharArray();
        Mask(masked, FencedBlock().Matches(text));
        List<IndexedMention> found = [];
        var maskedText = new string(masked);
        foreach (Match match in MarkdownLink().Matches(maskedText))
        {
            var target = match.Groups["angle"].Success ? match.Groups["angle"].Value : match.Groups["target"].Value;
            if (LinkTarget(target) is { } mention)
            {
                found.Add(new IndexedMention(match.Index, mention));
            }
        }

        Mask(masked, MarkdownLink().Matches(maskedText));
        maskedText = new string(masked);
        foreach (Match match in InlineCode().Matches(maskedText))
        {
            if (Candidate(match.Groups["code"].Value.Trim()) is { } mention)
            {
                found.Add(new IndexedMention(match.Index, mention));
            }
        }

        Mask(masked, InlineCode().Matches(maskedText));
        maskedText = new string(masked);
        foreach (Match match in BarePath().Matches(maskedText))
        {
            if (Candidate(match.Value.TrimEnd(TrailingPunctuation), trimTrailing: true) is { } mention)
            {
                found.Add(new IndexedMention(match.Index, mention));
            }
        }

        found.Sort(static (left, right) => left.Index.CompareTo(right.Index));
        var mentions = new MediaPathMention[found.Count];
        for (var index = 0; index < found.Count; index++)
        {
            mentions[index] = found[index].Mention;
        }

        return mentions;
    }

    private static MediaPathMention? LinkTarget(string target)
    {
        target = target.Trim();
        if (target.Length == 0 || target.StartsWith('#'))
        {
            return null;
        }

        if (target.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            target = target["file://".Length..];
            if (target.Length > 2 && target[0] == '/' && char.IsAsciiLetter(target[1]) && target[2] == ':')
            {
                target = target[1..];
            }
        }
        else if (HasUrlScheme(target))
        {
            return null;
        }

        target = Uri.UnescapeDataString(target);
        int? line = null;
        if (LineAnchor().Match(target) is { Success: true } anchor)
        {
            line = int.Parse(anchor.Groups["line"].ValueSpan, CultureInfo.InvariantCulture);
            target = target[..anchor.Index];
        }

        var mention = Candidate(target);
        return mention is null || line is null ? mention : mention with { Line = line };
    }

    private static MediaPathMention? Candidate(string value, bool trimTrailing = false)
    {
        if (value.Length == 0 || value.Contains('\n') || value.Contains("://", StringComparison.Ordinal) || HasUrlScheme(value))
        {
            return null;
        }

        var path = value;
        int? line = null;
        if (LineSuffix().Match(value) is { Success: true } suffix && suffix.Index > 0 && !IsDriveOnly(value[..suffix.Index]))
        {
            path = value[..suffix.Index];
            line = int.Parse(suffix.Groups["line"].ValueSpan, CultureInfo.InvariantCulture);
        }

        if (trimTrailing)
        {
            path = path.TrimEnd(TrailingPunctuation);
        }

        return path.Length == 0 || IsDriveOnly(path) || path is "/" or "~" or "~/" or "." or ".."
            ? null
            : new MediaPathMention(path, line);
    }

    private static bool HasUrlScheme(string value)
    {
        var colon = value.IndexOf(':');
        if (colon <= 1 || !char.IsAsciiLetter(value[0]))
        {
            return false;
        }

        foreach (var character in value.AsSpan(0, colon))
        {
            if (!char.IsAsciiLetterOrDigit(character) && character is not ('+' or '-'))
            {
                return false;
            }
        }

        return colon + 1 >= value.Length || !char.IsAsciiDigit(value[colon + 1]);
    }

    private static bool IsDriveOnly(string value) =>
        value.Length <= 3 && value.Length >= 2 && char.IsAsciiLetter(value[0]) && value[1] == ':';

    private static void Mask(char[] masked, MatchCollection matches)
    {
        foreach (Match match in matches)
        {
            Array.Fill(masked, ' ', match.Index, match.Length);
        }
    }

    [GeneratedRegex(@"^(?<fence>`{3,}|~{3,})[^\n]*\n.*?(?:^\k<fence>[^\n]*$|\z)", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex FencedBlock();

    [GeneratedRegex(@"!?\[[^\]\n]*\]\(\s*(?:<(?<angle>[^>\n]+)>|(?<target>[^)\s]+))(?:\s+""[^""\n]*"")?\s*\)")]
    private static partial Regex MarkdownLink();

    [GeneratedRegex(@"(?<!`)`(?<code>[^`\n]+)`(?!`)")]
    private static partial Regex InlineCode();

    [GeneratedRegex(@"(?<![\w/\\.:~-])(?:[A-Za-z]:[\\/]|\\\\[^\s\\/""'`<>|]+\\|~/|/(?=[^\s/]))[^\s""'`<>|()\[\]{}*?]*")]
    private static partial Regex BarePath();

    [GeneratedRegex(@":(?<line>\d+)(?::\d+)?$")]
    private static partial Regex LineSuffix();

    [GeneratedRegex(@"#L(?<line>\d+)(?:C\d+)?(?:-L?\d+(?:C\d+)?)?$")]
    private static partial Regex LineAnchor();
}
