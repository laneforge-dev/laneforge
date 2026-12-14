namespace Laneforge.Git.Process;

internal static class XcodeGitShim
{
    private const string ShimPath = "/usr/bin/git";
    private const string CommandLineToolsGit = "/Library/Developer/CommandLineTools/usr/bin/git";
    private const string SelectedDeveloperFolder = "/var/db/xcode_select_link";

    public static bool IsUsable(string path)
    {
        if (!OperatingSystem.IsMacOS() || !string.Equals(Path.GetFullPath(path), ShimPath, StringComparison.Ordinal))
        {
            return true;
        }

        return File.Exists(CommandLineToolsGit) || Directory.Exists(SelectedDeveloperFolder);
    }
}
