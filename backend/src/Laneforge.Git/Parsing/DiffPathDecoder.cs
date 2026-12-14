using System.Text;

namespace Laneforge.Git.Parsing;

internal static class DiffPathDecoder
{
    private const int StackLimit = 1024;

    public static string Decode(ReadOnlySpan<byte> header)
    {
        if (header.IsEmpty)
        {
            return string.Empty;
        }

        if (header[0] != (byte)'"')
        {
            var length = (header.Length - "a/ b/".Length) / 2;
            return length <= 0 ? string.Empty : GitText.Decode(header.Slice(2, length));
        }

        var end = QuotedEnd(header);
        var quoted = header[1..end];
        if (quoted.Length <= StackLimit)
        {
            Span<byte> buffer = stackalloc byte[quoted.Length];
            return Unescape(quoted, buffer);
        }

        var rented = new byte[quoted.Length];
        return Unescape(quoted, rented);
    }

    private static int QuotedEnd(ReadOnlySpan<byte> header)
    {
        for (var index = 1; index < header.Length; index++)
        {
            if (header[index] == (byte)'\\')
            {
                index++;
            }
            else if (header[index] == (byte)'"')
            {
                return index;
            }
        }

        return header.Length;
    }

    private static string Unescape(ReadOnlySpan<byte> quoted, Span<byte> buffer)
    {
        var length = 0;
        for (var index = 0; index < quoted.Length; index++)
        {
            var current = quoted[index];
            if (current != (byte)'\\' || index + 1 >= quoted.Length)
            {
                buffer[length++] = current;
                continue;
            }

            var next = quoted[++index];
            if (next is >= (byte)'0' and <= (byte)'7' && index + 2 < quoted.Length)
            {
                buffer[length++] = (byte)(((next - '0') << 6) | ((quoted[index + 1] - '0') << 3) | (quoted[index + 2] - '0'));
                index += 2;
                continue;
            }

            buffer[length++] = next switch
            {
                (byte)'n' => (byte)'\n',
                (byte)'t' => (byte)'\t',
                (byte)'r' => (byte)'\r',
                (byte)'a' => 7,
                (byte)'b' => 8,
                (byte)'f' => 12,
                (byte)'v' => 11,
                _ => next
            };
        }

        var path = buffer[..length];
        return Encoding.UTF8.GetString(path.Length >= 2 && path[1] == (byte)'/' ? path[2..] : path);
    }
}
