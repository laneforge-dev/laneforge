using System.Text.Json;

namespace Laneforge.App.Mediator;

internal static class ValidationRules
{
    public static bool NotEmpty(string? value) => !string.IsNullOrWhiteSpace(value);

    public static bool NotEmpty(Guid value) => value != Guid.Empty;

    public static bool IsDefined<TEnum>(TEnum value)
        where TEnum : struct, Enum => Enum.IsDefined(value);

    public static bool InRange(int value, int minimum, int maximum) => value >= minimum && value <= maximum;

    public static bool MaximumLength(string? value, int maximum) => value is null || value.Length <= maximum;

    public static FieldErrorContract[] Fields(IReadOnlyList<ValidationFailure> failures)
    {
        var fields = new FieldErrorContract[failures.Count];
        for (var i = 0; i < fields.Length; i++)
        {
            var (property, error) = failures[i];
            fields[i] = new FieldErrorContract(JsonNamingPolicy.CamelCase.ConvertName(property), error.Code, error.Text, error.Values);
        }

        return fields;
    }

    public static IReadOnlyDictionary<string, string[]> Group(IReadOnlyList<ValidationFailure> failures)
    {
        var grouped = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        for (var i = 0; i < failures.Count; i++)
        {
            var name = JsonNamingPolicy.CamelCase.ConvertName(failures[i].PropertyName);
            if (!grouped.TryGetValue(name, out var messages))
            {
                messages = [];
                grouped[name] = messages;
            }

            messages.Add(failures[i].Error.Text);
        }

        var result = new Dictionary<string, string[]>(grouped.Count, StringComparer.Ordinal);
        foreach (var pair in grouped)
        {
            result[pair.Key] = [.. pair.Value];
        }

        return result;
    }
}
