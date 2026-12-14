namespace Laneforge.Git.Transactions;

internal static class GitStaging
{
    public const string FallbackFolder = ".laneforge-staging";

    private static readonly AsyncLocal<bool> CrossVolume = new();

    public static bool SimulateCrossVolume
    {
        get => CrossVolume.Value;
        set => CrossVolume.Value = value;
    }

    public static string LockReason(GitOperationId operation) => $"laneforge:{operation}";

    public static string PreferredRoot(string commonDirectory) => Path.Combine(commonDirectory, "laneforge", "staging");

    public static string Choose(string commonDirectory, string finalPath, GitOperationId operation)
    {
        var fullFinal = Path.GetFullPath(finalPath);
        var leaf = Path.GetFileName(fullFinal.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var finalParent = Path.GetDirectoryName(fullFinal)!;
        Directory.CreateDirectory(finalParent);
        var preferredRoot = PreferredRoot(commonDirectory);
        if (CanMove(preferredRoot, finalParent, operation))
        {
            return Path.Combine(preferredRoot, operation.ToString(), leaf);
        }

        var fallbackRoot = Path.Combine(finalParent, FallbackFolder);
        var created = Directory.CreateDirectory(fallbackRoot);
        if (OperatingSystem.IsWindows())
        {
            created.Attributes |= FileAttributes.Hidden;
        }

        return Path.Combine(fallbackRoot, operation.ToString(), leaf);
    }

    public static void DeleteOperationFolder(string staging)
    {
        var operationFolder = Path.GetDirectoryName(staging);
        if (operationFolder is null)
        {
            return;
        }

        GitFileSystem.DeleteDirectory(operationFolder);
        var root = Path.GetDirectoryName(operationFolder);
        if (root is not null
            && string.Equals(Path.GetFileName(root), FallbackFolder, StringComparison.Ordinal)
            && Directory.Exists(root)
            && !Directory.EnumerateFileSystemEntries(root).Any())
        {
            Directory.Delete(root);
        }
    }

    private static bool CanMove(string preferredRoot, string finalParent, GitOperationId operation)
    {
        if (SimulateCrossVolume)
        {
            return false;
        }

        var probe = Path.Combine(preferredRoot, $"{operation}.probe");
        var moved = Path.Combine(finalParent, $".laneforge-probe-{operation}");
        try
        {
            Directory.CreateDirectory(probe);
            Directory.Move(probe, moved);
            Directory.Move(moved, probe);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        finally
        {
            TryDelete(probe);
            TryDelete(moved);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (IOException)
        {
        }
    }
}
