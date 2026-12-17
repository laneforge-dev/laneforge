using System.Text.RegularExpressions;

namespace Laneforge.Agents.Common.Sessions;

internal static partial class TerminalText
{
    public static string Clean(string text) => text.Length == 0 ? text : AnsiEscape().Replace(text, string.Empty);

    [GeneratedRegex(@"\x1B\[[0-?]*[ -/]*[@-~]", RegexOptions.CultureInvariant)]
    private static partial Regex AnsiEscape();
}
