using System.Text;
using Laneforge.Common.Abstraction.Executables;
using Laneforge.Common.Abstraction.Processes;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Executables;
using Laneforge.Common.Processes;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Workspaces.Editors;

[SingletonService]
internal sealed class EditorCatalog(IExecutableLocator executables, IProcessRunner processes, IRuntimeFactory runtime)
{
    private const string CacheKey = "editors";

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

    private readonly IRuntimeCache<string, IReadOnlyList<DetectedEditor>> _detected = runtime.CreateCache<string, IReadOnlyList<DetectedEditor>>(
        new RuntimeCacheOptions("editors") { Lifetime = TimeSpan.FromMinutes(5) });

    public Task<IReadOnlyList<DetectedEditor>> DetectAsync(CancellationToken cancellationToken) =>
        _detected.GetOrCreateAsync(CacheKey, (_, token) => DetectAllAsync(token), cancellationToken).AsTask();

    private async Task<IReadOnlyList<DetectedEditor>> DetectAllAsync(CancellationToken cancellationToken)
    {
        var editors = new List<DetectedEditor>();
        if (OperatingSystem.IsWindows() && await FindVisualStudioAsync(cancellationToken) is { } visualStudio)
        {
            editors.Add(new DetectedEditor("visualstudio", "Visual Studio", visualStudio, []));
        }

        foreach (var candidate in Candidates)
        {
            if (await FindAsync(candidate, cancellationToken) is { } editor)
            {
                editors.Add(editor);
            }
        }

        return editors;
    }

    private async Task<DetectedEditor?> FindAsync(EditorCandidate candidate, CancellationToken cancellationToken)
    {
        var lookup = await executables.FindAsync(
            new ExecutableQuery(candidate.Command) { KnownDirectories = ["/opt/homebrew/bin", "/usr/local/bin", ToolboxScripts()] },
            cancellationToken);
        if (lookup.Path is { } path)
        {
            return new DetectedEditor(candidate.Id, candidate.Name, path, []);
        }

        if (OperatingSystem.IsMacOS())
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var bundle in candidate.MacBundles)
            {
                foreach (var folder in new[] { "/Applications", Path.Combine(home, "Applications") })
                {
                    var bundlePath = Path.Combine(folder, bundle);
                    if (Directory.Exists(bundlePath))
                    {
                        return new DetectedEditor(candidate.Id, candidate.Name, "/usr/bin/open", ["-a", bundlePath]);
                    }
                }
            }
        }

        if (OperatingSystem.IsWindows())
        {
            foreach (var relative in candidate.WindowsPaths)
            {
                foreach (var root in WindowsRoots())
                {
                    var executable = Path.Combine(root, relative);
                    if (File.Exists(executable))
                    {
                        return new DetectedEditor(candidate.Id, candidate.Name, executable, []);
                    }
                }
            }

            if (FindJetBrainsInstall(candidate) is { } jetBrains)
            {
                return new DetectedEditor(candidate.Id, candidate.Name, jetBrains, []);
            }
        }

        return null;
    }

    private static string ToolboxScripts() => OperatingSystem.IsWindows()
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JetBrains", "Toolbox", "scripts")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support", "JetBrains", "Toolbox", "scripts");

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

            var folders = Directory.GetDirectories(jetBrains, candidate.JetBrainsFolder + "*");
            Array.Sort(folders, StringComparer.OrdinalIgnoreCase);
            for (var index = folders.Length - 1; index >= 0; index--)
            {
                var executable = Path.Combine(folders[index], "bin", candidate.Command + "64.exe");
                if (File.Exists(executable))
                {
                    return executable;
                }
            }
        }

        return null;
    }

    private static List<string> WindowsRoots()
    {
        var roots = new List<string>(3);
        foreach (var folder in new[] { Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 })
        {
            var root = Environment.GetFolderPath(folder);
            if (!string.IsNullOrEmpty(root))
            {
                roots.Add(root);
            }
        }

        return roots;
    }

    private async Task<string?> FindVisualStudioAsync(CancellationToken cancellationToken)
    {
        var vswhere = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft Visual Studio", "Installer", "vswhere.exe");
        if (!File.Exists(vswhere))
        {
            return null;
        }

        using var result = await processes.RunAsync(
            new ProcessRequest(vswhere, ["-latest", "-property", "productPath"]) { Timeout = TimeSpan.FromSeconds(5) },
            cancellationToken);
        if (!result.Succeeded)
        {
            return null;
        }

        var output = Encoding.UTF8.GetString(result.Output.WrittenSpan).Trim();
        return File.Exists(output) ? output : null;
    }
}
