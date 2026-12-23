namespace Laneforge.App.Tasks.Models;

internal readonly record struct TaskRank(string Value) : IComparable<TaskRank>
{
    private const string Digits = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    public static TaskRank First() => Between(null, null);

    public static TaskRank Between(string? before, string? after)
    {
        var low = before ?? "";
        ThrowIfInvalid(low, nameof(before));
        if (after is not null)
        {
            ThrowIfInvalid(after, nameof(after));
            if (after.Length == 0 || string.CompareOrdinal(low, after) >= 0)
            {
                throw new ArgumentException($"Rank '{low}' must sort before '{after}'.", nameof(after));
            }
        }

        return new TaskRank(Midpoint(low, after));
    }

    public int CompareTo(TaskRank other) => string.CompareOrdinal(Value, other.Value);

    public override string ToString() => Value;

    private static string Midpoint(string low, string? high)
    {
        if (high is not null)
        {
            var common = 0;
            while (common < high.Length && DigitAt(low, common) == high[common])
            {
                common++;
            }

            if (common > 0)
            {
                return string.Concat(high.AsSpan(0, common), Midpoint(Tail(low, common), high[common..]));
            }
        }

        var lowDigit = low.Length > 0 ? Digits.IndexOf(low[0], StringComparison.Ordinal) : 0;
        var highDigit = high is not null ? Digits.IndexOf(high[0], StringComparison.Ordinal) : Digits.Length;
        if (highDigit - lowDigit > 1)
        {
            return Digits[(lowDigit + highDigit + 1) / 2].ToString();
        }

        if (high is not null && high.Length > 1)
        {
            return high[..1];
        }

        return string.Concat(Digits.AsSpan(lowDigit, 1), Midpoint(Tail(low, 1), null));
    }

    private static char DigitAt(string value, int index) => index < value.Length ? value[index] : Digits[0];

    private static string Tail(string value, int start) => start < value.Length ? value[start..] : "";

    private static void ThrowIfInvalid(string value, string name)
    {
        foreach (var digit in value)
        {
            if (!Digits.Contains(digit, StringComparison.Ordinal))
            {
                throw new ArgumentException($"Rank '{value}' contains a character outside base 62.", name);
            }
        }

        if (value.Length > 0 && value[^1] == Digits[0])
        {
            throw new ArgumentException($"Rank '{value}' must not end with '0'.", name);
        }
    }
}
