namespace Laneforge.Git.Process;

internal static class XcodeGitShim
{
    private const string ShimPath = "/usr/bin/git";
    private const string CommandLineToolsGit = "/Library/Developer/CommandLineTools/usr/bin/git";
    private const string SelectedDeveloperFolder = "/var/db/xcode_select_link";
    private const string DeveloperGit = "usr/bin/git";

    public static string? Resolve(string path)
    {
        if (!OperatingSystem.IsMacOS() || !string.Equals(Path.GetFullPath(path), ShimPath, StringComparison.Ordinal))
        {
            return path;
        }

        if (SelectedGit() is { } selected)
        {
            return selected;
        }

        return File.Exists(CommandLineToolsGit) ? CommandLineToolsGit : null;
    }

    private static string? SelectedGit()
    {
        try
        {
            if (Directory.ResolveLinkTarget(SelectedDeveloperFolder, returnFinalTarget: true) is not { } developer)
            {
                return null;
            }

            var git = Path.Combine(developer.FullName, DeveloperGit);
            return File.Exists(git) ? git : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
