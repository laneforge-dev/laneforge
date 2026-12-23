using System.Globalization;
using System.Text;

namespace Laneforge.Cli.Messages;

internal static class IcuFormatter
{
    private const char Apostrophe = '\'';
    private const char Open = '{';
    private const char Close = '}';

    public static string Format(string pattern, IReadOnlyDictionary<string, string> values) => Format(pattern, values, null);

    private static string Format(string pattern, IReadOnlyDictionary<string, string> values, string? pluralNumber)
    {
        var result = new StringBuilder(pattern.Length + 16);
        var index = 0;
        while (index < pattern.Length)
        {
            var current = pattern[index];
            if (current == Apostrophe)
            {
                index = AppendQuoted(pattern, index, result);
            }
            else if (current == Open)
            {
                var end = MatchingClose(pattern, index);
                result.Append(Argument(pattern[(index + 1)..end], values));
                index = end + 1;
            }
            else if (current == '#' && pluralNumber is not null)
            {
                result.Append(pluralNumber);
                index++;
            }
            else
            {
                result.Append(current);
                index++;
            }
        }

        return result.ToString();
    }

    private static int AppendQuoted(string pattern, int index, StringBuilder result)
    {
        var next = index + 1;
        if (next < pattern.Length && pattern[next] == Apostrophe)
        {
            result.Append(Apostrophe);
            return index + 2;
        }

        if (next < pattern.Length && pattern[next] is Open or Close)
        {
            var end = pattern.IndexOf(Apostrophe, next);
            if (end < 0)
            {
                end = pattern.Length;
            }

            result.Append(pattern, next, end - next);
            return Math.Min(end + 1, pattern.Length);
        }

        result.Append(Apostrophe);
        return next;
    }

    private static int MatchingClose(string pattern, int open)
    {
        var depth = 0;
        for (var index = open; index < pattern.Length; index++)
        {
            if (pattern[index] == Apostrophe && index + 1 < pattern.Length && pattern[index + 1] is Open or Close)
            {
                var end = pattern.IndexOf(Apostrophe, index + 1);
                index = end < 0 ? pattern.Length : end;
            }
            else if (pattern[index] == Open)
            {
                depth++;
            }
            else if (pattern[index] == Close && --depth == 0)
            {
                return index;
            }
        }

        throw new FormatException("Unbalanced braces in message.");
    }

    private static string Argument(string body, IReadOnlyDictionary<string, string> values)
    {
        var first = body.IndexOf(',');
        var name = (first < 0 ? body : body[..first]).Trim();
        if (!values.TryGetValue(name, out var value))
        {
            throw new FormatException($"Missing value '{name}'.");
        }

        if (first < 0)
        {
            return value;
        }

        var second = body.IndexOf(',', first + 1);
        var type = (second < 0 ? body[(first + 1)..] : body[(first + 1)..second]).Trim();
        var style = second < 0 ? string.Empty : body[(second + 1)..].Trim();
        return type switch
        {
            "number" => Number(value, style),
            "date" => Date(value),
            "plural" => Plural(value, style, values),
            "select" => Select(value, style, values),
            _ => throw new FormatException($"Unsupported argument type '{type}'.")
        };
    }

    private static string Number(string value, string style)
    {
        var number = ParseNumber(value);
        if (style.StartsWith("::.", StringComparison.Ordinal))
        {
            var decimals = style.Count(character => character == '0');
            return number.ToString("F" + decimals, CultureInfo.InvariantCulture);
        }

        return number.ToString("#,##0.###", CultureInfo.InvariantCulture);
    }

    private static string Date(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToString("MMM d, yyyy", CultureInfo.InvariantCulture);

    private static string Plural(string value, string options, IReadOnlyDictionary<string, string> values)
    {
        var number = ParseNumber(value);
        var branches = Branches(options);
        var exact = "=" + number.ToString(CultureInfo.InvariantCulture);
        var category = number == 1 ? "one" : "other";
        var branch = branches.GetValueOrDefault(exact) ?? branches.GetValueOrDefault(category) ?? branches.GetValueOrDefault("other")
            ?? throw new FormatException("Plural without 'other'.");
        return Format(branch, values, number.ToString("#,##0.###", CultureInfo.InvariantCulture));
    }

    private static string Select(string value, string options, IReadOnlyDictionary<string, string> values)
    {
        var branches = Branches(options);
        var branch = branches.GetValueOrDefault(value) ?? branches.GetValueOrDefault("other") ?? throw new FormatException("Select without 'other'.");
        return Format(branch, values, null);
    }

    private static Dictionary<string, string> Branches(string options)
    {
        var branches = new Dictionary<string, string>(StringComparer.Ordinal);
        var index = 0;
        while (index < options.Length)
        {
            var open = options.IndexOf(Open, index);
            if (open < 0)
            {
                break;
            }

            var key = options[index..open].Trim();
            var close = MatchingClose(options, open);
            branches[key] = options[(open + 1)..close];
            index = close + 1;
        }

        return branches;
    }

    private static double ParseNumber(string value) =>
        double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
}
