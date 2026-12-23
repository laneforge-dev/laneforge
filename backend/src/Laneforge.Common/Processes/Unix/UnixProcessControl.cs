using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.Versioning;
using Laneforge.Common.Abstraction.Processes;

namespace Laneforge.Common.Processes.Unix;

[SingletonService(typeof(IProcessControl))]
[UnsupportedOSPlatform("windows")]
internal sealed class UnixProcessControl : IProcessControl
{
    public Task<bool> InterruptAsync(int processId, CancellationToken cancellationToken) =>
        cancellationToken.IsCancellationRequested
            ? Task.FromCanceled<bool>(cancellationToken)
            : Task.FromResult(UnixSignals.Kill(processId, UnixSignals.Interrupt) == 0);

    public async Task<bool> StopAsync(int processId, TimeSpan grace, CancellationToken cancellationToken)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            if (grace > TimeSpan.Zero)
            {
                if (!await InterruptAsync(processId, cancellationToken))
                {
                    return false;
                }

                if (await ExitsWithinAsync(process, grace, cancellationToken)
                    || (UnixSignals.Kill(processId, UnixSignals.Terminate) == 0 && await ExitsWithinAsync(process, grace, cancellationToken)))
                {
                    return true;
                }
            }

            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return false;
        }
    }

    private static async Task<bool> ExitsWithinAsync(Process process, TimeSpan limit, CancellationToken cancellationToken)
    {
        using var timeout = new CancellationTokenSource(limit, TimeProvider.System);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        try
        {
            await process.WaitForExitAsync(linked.Token);
            return true;
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
