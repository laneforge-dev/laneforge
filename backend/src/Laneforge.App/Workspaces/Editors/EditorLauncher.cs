using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.App.Workspaces.Editors.Exceptions;
using Laneforge.Common.Abstraction.Processes;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Common.Processes;

namespace Laneforge.App.Workspaces.Editors;

[SingletonService]
internal sealed class EditorLauncher(EditorCatalog catalog, ISettings<GeneralSettings> general, IProcessRunner processes)
{
    public async Task OpenAsync(string folder, string? file, CancellationToken cancellationToken)
    {
        var detected = await catalog.DetectAsync(cancellationToken);
        var command = Resolve((general.Current.Editor ?? string.Empty).Trim(), detected, folder, file);
        IRunningProcess process;
        try
        {
            process = processes.Start(new ProcessRequest(command.Executable, command.Arguments) { WorkingDirectory = folder, Launch = ProcessLaunch.Detached });
        }
        catch (ProcessStartException)
        {
            throw new EditorLaunchFailedException(command.Executable);
        }

        _ = ReleaseAfterExitAsync(process);
    }

    internal static EditorCommand Resolve(string configured, IReadOnlyList<DetectedEditor> detected, string folder, string? file)
    {
        IReadOnlyList<string> targets = file is null ? [folder] : [folder, file];
        if (configured.Length == 0)
        {
            return detected.Count == 0 ? throw NoEditor() : new EditorCommand(detected[0].Executable, [.. detected[0].Arguments, .. targets]);
        }

        foreach (var editor in detected)
        {
            if (string.Equals(editor.Id, configured, StringComparison.Ordinal))
            {
                return new EditorCommand(editor.Executable, [.. editor.Arguments, .. targets]);
            }
        }

        var parts = EditorCommandLine.Split(configured);
        if (parts.Count == 0)
        {
            throw NoEditor();
        }

        var arguments = new List<string>(parts.Count + targets.Count);
        var placeholder = false;
        for (var index = 1; index < parts.Count; index++)
        {
            placeholder |= parts[index].Contains(EditorCommandLine.PathPlaceholder, StringComparison.Ordinal);
            arguments.Add(parts[index].Replace(EditorCommandLine.PathPlaceholder, file ?? folder, StringComparison.Ordinal));
        }

        if (!placeholder)
        {
            arguments.AddRange(targets);
        }

        return new EditorCommand(parts[0], arguments);
    }

    private static EditorUnavailableException NoEditor() =>
        new("Laneforge found no editor. Choose one in Settings → Tools → Editor.");

    private static async Task ReleaseAfterExitAsync(IRunningProcess process)
    {
        await using (process)
        {
            try
            {
                await process.WaitForExitAsync(CancellationToken.None);
            }
            catch (InvalidOperationException)
            {
            }
        }
    }
}
