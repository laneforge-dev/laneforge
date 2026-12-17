namespace Laneforge.App.Workspaces.Lanes;

internal static class LaneNameRules
{
    public const string MainLaneName = "Main";

    private const int MaxLength = 64;
    private const string ReservedName = "main";

    public static bool IsValid(ReadOnlySpan<char> name)
    {
        if (name.IsEmpty || name.Length > MaxLength || !IsLowerAlphaNumeric(name[0]))
        {
            return false;
        }

        for (var index = 1; index < name.Length; index++)
        {
            if (!IsLowerAlphaNumeric(name[index]) && name[index] != '-')
            {
                return false;
            }
        }

        return !name.Equals(ReservedName, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsLowerAlphaNumeric(char character) => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character);
}
