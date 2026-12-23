namespace Laneforge.Git.Parsing;

internal static class VersionNumbers
{
    public static Version? Parse(ReadOnlySpan<byte> text)
    {
        Span<int> parts = stackalloc int[3];
        var count = 0;
        var start = 0;
        for (var index = 0; index <= text.Length && count < 3; index++)
        {
            if (index < text.Length && char.IsAsciiDigit((char)text[index]))
            {
                continue;
            }

            if (index == start || !GitText.TryParseInt(text[start..index], out parts[count]))
            {
                break;
            }

            count++;
            if (index == text.Length || text[index] != (byte)'.')
            {
                break;
            }

            start = index + 1;
        }

        return count switch
        {
            >= 3 => new Version(parts[0], parts[1], parts[2]),
            2 => new Version(parts[0], parts[1]),
            _ => null
        };
    }

    public static string? Find(ReadOnlySpan<byte> text)
    {
        for (var index = 0; index < text.Length; index++)
        {
            if (!char.IsAsciiDigit((char)text[index]) || (index > 0 && char.IsAsciiDigit((char)text[index - 1])))
            {
                continue;
            }

            var end = index;
            var dots = 0;
            while (end < text.Length && (char.IsAsciiDigit((char)text[end]) || (text[end] == (byte)'.' && end + 1 < text.Length && char.IsAsciiDigit((char)text[end + 1]) && dots < 2)))
            {
                if (text[end] == (byte)'.')
                {
                    dots++;
                }

                end++;
            }

            if (dots >= 1)
            {
                return GitText.Decode(text[index..end]);
            }
        }

        return null;
    }
}
