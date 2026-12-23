namespace Laneforge.App.Workspaces.Lanes;

internal static class LaneNameRules
{
    public const string MainLaneName = "Main";
    public const int MaxLength = 80;

    private const string ReservedName = "main";

    public static string Normalize(string? name) => name?.Trim() ?? "";

    public static bool IsValid(string? name)
    {
        var trimmed = Normalize(name);
        if (trimmed.Length == 0 || trimmed.Length > MaxLength || trimmed.Equals(ReservedName, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        foreach (var character in trimmed)
        {
            if (char.IsControl(character))
            {
                return false;
            }
        }

        return true;
    }

    public static string Shorten(string text)
    {
        var trimmed = Normalize(string.Create(text.Length, text, static (span, source) =>
        {
            for (var index = 0; index < source.Length; index++)
            {
                span[index] = char.IsControl(source[index]) ? ' ' : source[index];
            }
        }));
        return trimmed.Length <= MaxLength ? trimmed : trimmed[..MaxLength].TrimEnd();
    }
}
