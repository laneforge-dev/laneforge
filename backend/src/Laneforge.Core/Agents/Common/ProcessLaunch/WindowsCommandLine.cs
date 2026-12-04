using System.Text;

namespace Laneforge.Core.Agents.Common.ProcessLaunch;

internal static class WindowsCommandLine
{
    private const string EscapedPercent = "%%cd:~,%";
    private static readonly string[] CommandScriptExtensions = [".cmd", ".bat"];

    public static bool RequiresCommandShell(string executablePath) =>
        CommandScriptExtensions.Contains(Path.GetExtension(executablePath), StringComparer.OrdinalIgnoreCase);

    public static string BuildCommandShellArguments(string executablePath, IReadOnlyList<string> arguments) =>
        $"/d /v:off /s /c \"{string.Join(' ', new[] { executablePath }.Concat(arguments).Select(Quote))}\"";

    internal static string Quote(string argument)
    {
        if (argument.Contains('\0'))
        {
            throw new ArgumentException("Arguments passed through cmd.exe must not contain NUL characters.", nameof(argument));
        }

        var builder = new StringBuilder(argument.Length + 2).Append('"');
        var backslashes = 0;
        foreach (var character in argument.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' '))
        {
            switch (character)
            {
                case '\\':
                    backslashes++;
                    builder.Append(character);
                    continue;
                case '"':
                    builder.Append('\\', backslashes).Append("\"\"");
                    break;
                case '%':
                    builder.Append(EscapedPercent);
                    break;
                default:
                    builder.Append(character);
                    break;
            }

            backslashes = 0;
        }

        return builder.Append('\\', backslashes).Append('"').ToString();
    }
}
