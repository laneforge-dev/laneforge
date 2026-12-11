using System.Diagnostics;
using Laneforge.Host.Abstraction.Settings;
using Laneforge.Host.Features.Settings.Models;

namespace Laneforge.Host.Features.Settings.Services;

[SingletonService(typeof(IEditorCatalog))]
internal sealed class EditorCatalog : IEditorCatalog
{
    private static readonly EditorCandidate[] Candidates =
    [
        new("vscode", "Visual Studio Code", "code", ["Visual Studio Code.app"], [@"Programs\Microsoft VS Code\bin\code.cmd", @"Microsoft VS Code\bin\code.cmd"]),
        new("cursor", "Cursor", "cursor", ["Cursor.app"], [@"Programs\cursor\Cursor.exe"]),
        new("rider", "JetBrains Rider", "rider", ["Rider.app"], [], "JetBrains Rider"),
        new("intellij", "IntelliJ IDEA", "idea", ["IntelliJ IDEA.app", "IntelliJ IDEA Ultimate.app", "IntelliJ IDEA CE.app"], [], "IntelliJ IDEA"),
        new("webstorm", "WebStorm", "webstorm", ["WebStorm.app"], [], "WebStorm"),
        new("pycharm", "PyCharm", "pycharm", ["PyCharm.app", "PyCharm Professional Edition.app", "PyCharm CE.app"], [], "PyCharm"),
        new("goland", "GoLand", "goland", ["GoLand.app"], [], "GoLand"),
        new("clion", "CLion", "clion", ["CLion.app"], [], "CLion"),
        new("rustrover", "RustRover", "rustrover", ["RustRover.app"], [], "RustRover"),
        new("phpstorm", "PhpStorm", "phpstorm", ["PhpStorm.app"], [], "PhpStorm"),
        new("rubymine", "RubyMine", "rubymine", ["RubyMine.app"], [], "RubyMine"),
        new("zed", "Zed", "zed", ["Zed.app"], [@"Programs\Zed\Zed.exe"]),
        new("sublime", "Sublime Text", "subl", ["Sublime Text.app"], [@"Sublime Text\subl.exe", @"Sublime Text 3\subl.exe"])
    ];

    public IReadOnlyList<DetectedEditor> Detect()
    {
        List<DetectedEditor> editors = [];
        if (OperatingSystem.IsWindows() && FindVisualStudio() is { } visualStudio)
        {
            editors.Add(new DetectedEditor("visualstudio", "Visual Studio", visualStudio, []));
        }

        foreach (var candidate in Candidates)
        {
            if (Find(candidate) is { } editor)
            {
                editors.Add(editor);
            }
        }

        return editors;
    }

    private static DetectedEditor? Find(EditorCandidate candidate)
    {
        if (FindOnPath(candidate.Command) is { } onPath)
        {
            return new DetectedEditor(candidate.Id, candidate.Name, onPath, []);
        }

        if (FindToolboxScript(candidate.Command) is { } script)
        {
            return new DetectedEditor(candidate.Id, candidate.Name, script, []);
        }

        if (OperatingSystem.IsMacOS())
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var bundle = candidate.MacBundles
                .SelectMany(name => new[] { Path.Combine("/Applications", name), Path.Combine(home, "Applications", name) })
                .FirstOrDefault(Directory.Exists);
            return bundle is null ? null : new DetectedEditor(candidate.Id, candidate.Name, "/usr/bin/open", ["-a", bundle]);
        }

        if (OperatingSystem.IsWindows())
        {
            var executable = candidate.WindowsPaths
                .SelectMany(relative => WindowsRoots().Select(root => Path.Combine(root, relative)))
                .FirstOrDefault(File.Exists) ?? FindJetBrainsInstall(candidate);
            return executable is null ? null : new DetectedEditor(candidate.Id, candidate.Name, executable, []);
        }

        return null;
    }

    private static string? FindOnPath(string command)
    {
        IEnumerable<string> folders =
        [
            .. (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries),
            "/opt/homebrew/bin",
            "/usr/local/bin"
        ];
        IReadOnlyList<string> extensions = OperatingSystem.IsWindows() ? [".exe", ".cmd", ".bat"] : [string.Empty];
        return folders
            .SelectMany(folder => extensions.Select(extension => Path.Combine(folder, command + extension)))
            .FirstOrDefault(File.Exists);
    }

    private static string? FindToolboxScript(string command)
    {
        var folder = OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JetBrains", "Toolbox", "scripts")
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Library",
                "Application Support",
                "JetBrains",
                "Toolbox",
                "scripts");
        var path = Path.Combine(folder, OperatingSystem.IsWindows() ? command + ".cmd" : command);
        return File.Exists(path) ? path : null;
    }

    private static string? FindJetBrainsInstall(EditorCandidate candidate)
    {
        if (candidate.JetBrainsFolder is null)
        {
            return null;
        }

        foreach (var root in WindowsRoots())
        {
            var jetBrains = Path.Combine(root, "JetBrains");
            if (!Directory.Exists(jetBrains))
            {
                continue;
            }

            var executable = Directory.EnumerateDirectories(jetBrains, candidate.JetBrainsFolder + "*")
                .OrderDescending(StringComparer.OrdinalIgnoreCase)
                .Select(folder => Path.Combine(folder, "bin", candidate.Command + "64.exe"))
                .FirstOrDefault(File.Exists);
            if (executable is not null)
            {
                return executable;
            }
        }

        return null;
    }

    private static IEnumerable<string> WindowsRoots() =>
        new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
        }.Where(root => !string.IsNullOrEmpty(root));

    private static string? FindVisualStudio()
    {
        var vswhere = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            "Microsoft Visual Studio",
            "Installer",
            "vswhere.exe");
        if (!File.Exists(vswhere))
        {
            return null;
        }

        try
        {
            var startInfo = new ProcessStartInfo(vswhere)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var argument in new[] { "-latest", "-property", "productPath" })
            {
                startInfo.ArgumentList.Add(argument);
            }

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return null;
            }

            var output = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit(5000);
            return File.Exists(output) ? output : null;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    private sealed record EditorCandidate(
        string Id,
        string Name,
        string Command,
        IReadOnlyList<string> MacBundles,
        IReadOnlyList<string> WindowsPaths,
        string? JetBrainsFolder = null);
}
