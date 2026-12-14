namespace Laneforge.Git.Repositories;

internal readonly record struct GitDirectoryInfo(string GitDirectory, string CommonDirectory, string? WorktreeRoot, bool IsBare);
