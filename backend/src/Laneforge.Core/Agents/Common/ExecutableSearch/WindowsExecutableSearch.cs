using System.Runtime.Versioning;

namespace Laneforge.Core.Agents.Common.ExecutableSearch;

[SingletonService(typeof(IExecutableSearch))]
[SupportedOSPlatform("windows")]
internal sealed class WindowsExecutableSearch : IExecutableSearch
{
    private const string DefaultPathExtensions = ".COM;.EXE;.BAT;.CMD";
    private static readonly string[] LaunchableExtensions = [".EXE", ".COM", ".CMD", ".BAT"];

    private readonly Func<string, string?> _getVariable;
    private readonly Func<string, bool> _fileExists;

    public WindowsExecutableSearch()
        : this(Environment.GetEnvironmentVariable, File.Exists)
    {
    }

    internal WindowsExecutableSearch(Func<string, string?> getVariable, Func<string, bool> fileExists)
    {
        _getVariable = getVariable;
        _fileExists = fileExists;
    }

    public string? Find(string executableName)
    {
        var folders = SearchFolders();
        foreach (var extension in Extensions(executableName))
        {
            foreach (var folder in folders)
            {
                var candidate = folder + '\\' + executableName + extension;
                if (_fileExists(candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private List<string> SearchFolders()
    {
        List<string> folders =
        [
            .. (_getVariable("PATH") ?? string.Empty)
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(folder => folder.Trim('"'))
        ];

        if (_getVariable("USERPROFILE") is { Length: > 0 } home)
        {
            folders.Add(home.TrimEnd('\\') + @"\.local\bin");
            folders.Add(home.TrimEnd('\\') + @"\.claude\local");
        }

        if (_getVariable("APPDATA") is { Length: > 0 } appData)
        {
            folders.Add(appData.TrimEnd('\\') + @"\npm");
        }

        if (_getVariable("LOCALAPPDATA") is { Length: > 0 } localAppData)
        {
            folders.Add(localAppData.TrimEnd('\\') + @"\Microsoft\WinGet\Links");
        }

        return [.. folders.Where(folder => folder.Length > 0).Select(folder => folder.TrimEnd('\\', '/'))];
    }

    private IEnumerable<string> Extensions(string executableName)
    {
        var extension = Path.GetExtension(executableName);
        if (LaunchableExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            return [string.Empty];
        }

        var configured = (_getVariable("PATHEXT") is { Length: > 0 } pathExt ? pathExt : DefaultPathExtensions)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(candidate => LaunchableExtensions.Contains(candidate, StringComparer.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return configured
            .OrderBy(candidate => string.Equals(candidate, ".EXE", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .Select(candidate => candidate.ToLowerInvariant());
    }
}
