namespace Laneforge.Host.Common.Validation;

internal static class ValidationRules
{
    public static bool NotEmpty(string? value) => !string.IsNullOrWhiteSpace(value);

    public static bool NotEmpty(Guid value) => value != Guid.Empty;

    public static bool IsDefined<TEnum>(TEnum value) where TEnum : struct, Enum => Enum.IsDefined(value);

    public static bool InRange(int value, int minimum, int maximum) => value >= minimum && value <= maximum;

    public static bool MaximumLength(string? value, int maximum) => value is null || value.Length <= maximum;
}
