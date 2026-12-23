using System.Globalization;
using System.Text;

namespace Laneforge.Git.Parsing;

internal static class GitText
{
    private static ReadOnlySpan<byte> Whitespace => " \t\r\n\0"u8;

    public static string Decode(ReadOnlySpan<byte> span) => span.IsEmpty ? string.Empty : Encoding.UTF8.GetString(span);

    public static string DecodeTrimmed(ReadOnlySpan<byte> span) => Decode(TrimLine(span));

    public static ReadOnlySpan<byte> TrimLine(ReadOnlySpan<byte> span) => span.Trim(Whitespace);

    public static MemoryExtensions.SpanSplitEnumerator<byte> Fields(ReadOnlySpan<byte> span, byte separator) => span.Split(separator);

    public static int SplitFields(ReadOnlySpan<byte> span, Span<Range> fields, byte separator)
    {
        var count = 0;
        foreach (var range in span.Split(separator))
        {
            if (count == fields.Length)
            {
                return count + 1;
            }

            fields[count++] = range;
        }

        return count;
    }

    public static bool TryParseInt(ReadOnlySpan<byte> span, out int value) =>
        int.TryParse(span, NumberStyles.None, CultureInfo.InvariantCulture, out value);

    public static bool TryParseLong(ReadOnlySpan<byte> span, out long value) =>
        long.TryParse(span, NumberStyles.None, CultureInfo.InvariantCulture, out value);

    public static bool TryParseDate(ReadOnlySpan<byte> span, out DateTimeOffset value)
    {
        value = default;
        if (span.IsEmpty || span.Length > 64)
        {
            return false;
        }

        Span<char> chars = stackalloc char[64];
        var count = Encoding.UTF8.GetChars(span, chars);
        return DateTimeOffset.TryParse(chars[..count], CultureInfo.InvariantCulture, DateTimeStyles.None, out value);
    }

    public static ReadOnlySpan<byte> TrimLeadingNewlines(ReadOnlySpan<byte> span) => span.TrimStart("\n\r"u8);

    public static bool IsHex(ReadOnlySpan<byte> span)
    {
        foreach (var value in span)
        {
            if (!char.IsAsciiHexDigit((char)value))
            {
                return false;
            }
        }

        return true;
    }
}
