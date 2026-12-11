using Laneforge.Core.Git.Exceptions;
using Laneforge.Host.Features.Repositories.Exceptions;

namespace Laneforge.Host.Features.Repositories.Services;

[ScopedService]
internal sealed class GitInitializer(IGitCommandRunner git, IGitRepositoryReader gitReader)
{
    public const string InitialCommitMessage = "Initial commit";

    public async Task<string> InitializeAsync(string path, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(path))
        {
            throw new RepositoryFolderNotFoundException(path);
        }

        if (await gitReader.FindWorktreeRootAsync(path, cancellationToken) is not null)
        {
            throw new RepositoryAlreadyGitException(path);
        }

        var gitFolder = Path.Combine(path, ".git");
        var init = await git.ExecuteAsync(path, ["init"], null, cancellationToken);
        if (!init.Succeeded)
        {
            RemoveGitFolder(gitFolder);
            throw new RepositoryInitializeFailedException(path, init.CombinedOutput);
        }

        string[][] steps = [["add", "--all"], ["commit", "--allow-empty", "--message", InitialCommitMessage]];
        foreach (var arguments in steps)
        {
            var result = await git.ExecuteAsync(path, arguments, null, cancellationToken);
            if (!result.Succeeded)
            {
                RemoveGitFolder(gitFolder);
                throw new RepositoryInitializeFailedException(path, result.CombinedOutput);
            }
        }

        var branch = await git.ExecuteAsync(path, ["branch", "--show-current"], null, cancellationToken);
        return branch.StandardOutput.Trim();
    }

    private static void RemoveGitFolder(string gitFolder)
    {
        if (!Directory.Exists(gitFolder))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(gitFolder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(gitFolder, recursive: true);
    }
}
