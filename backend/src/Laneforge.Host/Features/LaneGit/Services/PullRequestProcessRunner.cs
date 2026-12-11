using System.ComponentModel;
using System.Diagnostics;
using Laneforge.Host.Abstraction.PullRequests;
using Laneforge.Host.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Services;

[SingletonService(typeof(IPullRequestProcessRunner))]
internal sealed class PullRequestProcessRunner(IAgentProcessLauncher launcher) : IPullRequestProcessRunner
{
    public async Task<PullRequestProcessResult> RunAsync(
        string executable,
        string workingDirectory,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken)
    {
        Process? process;
        try
        {
            var startInfo = launcher.CreateStartInfo(executable, workingDirectory, arguments);
            startInfo.Environment["GIT_OPTIONAL_LOCKS"] = "0";
            startInfo.Environment["LC_ALL"] = "C";
            startInfo.Environment.Remove("GIT_DIR");
            startInfo.Environment.Remove("GIT_WORK_TREE");
            startInfo.Environment.Remove("GIT_INDEX_FILE");
            process = launcher.Start(startInfo);
        }
        catch (Win32Exception)
        {
            return new PullRequestProcessResult(false, -1, string.Empty, string.Empty);
        }

        if (process is null)
        {
            return new PullRequestProcessResult(false, -1, string.Empty, string.Empty);
        }

        using (process)
        {
            process.StandardInput.Close();
            var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var error = process.StandardError.ReadToEndAsync(cancellationToken);
            try
            {
                await process.WaitForExitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                throw;
            }

            return new PullRequestProcessResult(true, process.ExitCode, await output, await error);
        }
    }
}
