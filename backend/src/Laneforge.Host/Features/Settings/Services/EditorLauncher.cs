using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Laneforge.Host.Abstraction.Settings;
using Laneforge.Host.Features.Settings.Exceptions;
using Laneforge.Host.Features.Settings.Models;

namespace Laneforge.Host.Features.Settings.Services;

[ScopedService]
internal sealed class EditorLauncher(ILaneforgeDatabase database, IEditorCatalog catalog)
{
    public const string PathPlaceholder = "{path}";

    public async Task OpenAsync(string folder, string? file, CancellationToken cancellationToken)
    {
        var values = await database.Settings.GetAllAsync(cancellationToken);
        var configured = values.GetValueOrDefault(SettingKeys.Editor)?.Trim();
        var detected = catalog.Detect();
        var (executable, arguments) = Resolve(configured, detected, folder, file);

        var startInfo = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = folder
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        try
        {
            using var process = Process.Start(startInfo);
            if (process is null)
            {
                throw LaunchFailed(executable);
            }
        }
        catch (Win32Exception)
        {
            throw LaunchFailed(executable);
        }
    }

    internal static (string Executable, IReadOnlyList<string> Arguments) Resolve(
        string? configured,
        IReadOnlyList<DetectedEditor> detected,
        string folder,
        string? file)
    {
        IReadOnlyList<string> targets = file is null ? [folder] : [folder, file];
        if (string.IsNullOrEmpty(configured))
        {
            var first = detected.FirstOrDefault() ?? throw NoEditor();
            return (first.Executable, [.. first.Arguments, .. targets]);
        }

        if (detected.FirstOrDefault(editor => editor.Id == configured) is { } chosen)
        {
            return (chosen.Executable, [.. chosen.Arguments, .. targets]);
        }

        var parts = SplitCommandLine(configured);
        if (parts.Count == 0)
        {
            throw NoEditor();
        }

        var rest = parts.Skip(1).ToList();
        if (!rest.Any(part => part.Contains(PathPlaceholder, StringComparison.Ordinal)))
        {
            return (parts[0], [.. rest, .. targets]);
        }

        return (parts[0], [.. rest.Select(part => part.Replace(PathPlaceholder, file ?? folder, StringComparison.Ordinal))]);
    }

    internal static IReadOnlyList<string> SplitCommandLine(string commandLine)
    {
        List<string> parts = [];
        var current = new StringBuilder();
        var quoted = false;
        var hasToken = false;
        foreach (var character in commandLine)
        {
            if (character == '"')
            {
                quoted = !quoted;
                hasToken = true;
            }
            else if (char.IsWhiteSpace(character) && !quoted)
            {
                if (hasToken)
                {
                    parts.Add(current.ToString());
                    current.Clear();
                    hasToken = false;
                }
            }
            else
            {
                current.Append(character);
                hasToken = true;
            }
        }

        if (hasToken)
        {
            parts.Add(current.ToString());
        }

        return parts;
    }

    private static EditorException NoEditor() => new(
        "No editor found",
        "Laneforge found no editor. Choose one in Settings → Tools → Editor.",
        ErrorCodes.EditorUnavailable);

    private static EditorException LaunchFailed(string executable) => new(
        "Editor did not start",
        $"Laneforge could not start '{executable}'. Check Settings → Tools → Editor.",
        ErrorCodes.EditorLaunchFailed);
}
