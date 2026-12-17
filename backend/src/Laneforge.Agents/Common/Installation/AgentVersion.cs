using System.Globalization;

namespace Laneforge.Agents.Common.Installation;

internal readonly record struct AgentVersion(int Major, int Minor, int Patch) : IComparable<AgentVersion>
{
    public static bool TryParse(ReadOnlySpan<char> text, out AgentVersion version)
    {
        version = default;
        for (var start = 0; start < text.Length; start++)
        {
            if (!char.IsAsciiDigit(text[start]) || start > 0 && (char.IsAsciiDigit(text[start - 1]) || text[start - 1] == '.'))
            {
                continue;
            }

            if (TryRead(text[start..], out version))
            {
                return true;
            }
        }

        return false;
    }

    public int CompareTo(AgentVersion other)
    {
        var major = Major.CompareTo(other.Major);
        if (major != 0)
        {
            return major;
        }

        var minor = Minor.CompareTo(other.Minor);
        return minor != 0 ? minor : Patch.CompareTo(other.Patch);
    }

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Major}.{Minor}.{Patch}");

    public static bool operator <(AgentVersion left, AgentVersion right) => left.CompareTo(right) < 0;

    public static bool operator >(AgentVersion left, AgentVersion right) => left.CompareTo(right) > 0;

    public static bool operator <=(AgentVersion left, AgentVersion right) => left.CompareTo(right) <= 0;

    public static bool operator >=(AgentVersion left, AgentVersion right) => left.CompareTo(right) >= 0;

    private static bool TryRead(ReadOnlySpan<char> text, out AgentVersion version)
    {
        version = default;
        Span<int> parts = stackalloc int[3];
        var position = 0;
        for (var index = 0; index < 3; index++)
        {
            var length = 0;
            while (position + length < text.Length && char.IsAsciiDigit(text[position + length]))
            {
                length++;
            }

            if (length == 0 || !int.TryParse(text.Slice(position, length), NumberStyles.None, CultureInfo.InvariantCulture, out parts[index]))
            {
                return false;
            }

            position += length;
            if (index < 2)
            {
                if (position >= text.Length || text[position] != '.')
                {
                    return false;
                }

                position++;
            }
        }

        version = new AgentVersion(parts[0], parts[1], parts[2]);
        return true;
    }
}
