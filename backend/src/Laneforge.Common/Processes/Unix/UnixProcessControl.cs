using System.ComponentModel;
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
        if (!await InterruptAsync(processId, cancellationToken))
        {
            return false;
        }

        try
        {
            using var process = System.Diagnostics.Process.GetProcessById(processId);
            using var timeout = new CancellationTokenSource(grace, TimeProvider.System);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
            try
            {
                await process.WaitForExitAsync(linked.Token);
                return true;
            }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                if (UnixSignals.Kill(processId, UnixSignals.Terminate) == 0)
                {
                    using var terminateTimeout = new CancellationTokenSource(grace, TimeProvider.System);
                    using var terminateLinked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, terminateTimeout.Token);
                    try
                    {
                        await process.WaitForExitAsync(terminateLinked.Token);
                        return true;
                    }
                    catch (OperationCanceledException) when (terminateTimeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
                    {
                    }
                }

                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(cancellationToken);
                return true;
            }
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return false;
        }
    }
}
