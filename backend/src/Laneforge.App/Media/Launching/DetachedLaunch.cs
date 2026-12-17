using Laneforge.Common.Abstraction.Processes;
using Laneforge.Common.Processes;

namespace Laneforge.App.Media.Launching;

internal static class DetachedLaunch
{
    public static Task StartAsync(IProcessRunner processes, string executable, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var process = processes.Start(new ProcessRequest(executable, arguments) { Launch = ProcessLaunch.Detached });
        _ = ReleaseAfterExitAsync(process);
        return Task.CompletedTask;
    }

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
