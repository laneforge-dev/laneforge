namespace Laneforge.Core.Agents.Common.ProcessLaunch;

internal static class WindowsCommandLine
{
    private static readonly string[] CommandScriptExtensions = [".cmd", ".bat"];

    public static bool RequiresCommandShell(string executablePath) =>
        CommandScriptExtensions.Contains(Path.GetExtension(executablePath), StringComparer.OrdinalIgnoreCase);

    public static string BuildCommandShellArguments(string executablePath, IReadOnlyList<string> arguments) =>
        $"/d /v:off /s /c \"{string.Join(' ', new[] { executablePath }.Concat(arguments).Select(Quote))}\"";

    internal static string Quote(string argument)
    {
        if (argument.IndexOfAny(['"', '%', '\0']) >= 0)
        {
            throw new ArgumentException(
                "Arguments passed through cmd.exe must not contain double quotes, percent signs or NUL characters.",
                nameof(argument));
        }

        var value = argument.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
        var trailingBackslashes = value.Length - value.TrimEnd('\\').Length;
        return $"\"{value}{new string('\\', trailingBackslashes)}\"";
    }
}
