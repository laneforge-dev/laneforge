using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.Versioning;
using Laneforge.Common.Abstraction.Processes;
using Microsoft.Extensions.Options;

namespace Laneforge.Common.Processes.Windows;

[SingletonService(typeof(IProcessControl))]
[SupportedOSPlatform("windows")]
internal sealed class WindowsProcessControl(IOptions<ProcessOptions> options, SelfCommand self) : IProcessControl
{
    private static readonly TimeSpan HelperTimeout = TimeSpan.FromSeconds(5);

    public async Task<bool> InterruptAsync(int processId, CancellationToken cancellationToken)
    {
        if (self.Create(options.Value.InterruptHelperPath, [ProcessInterruptHelper.Command, processId.ToString(CultureInfo.InvariantCulture)]) is not { } startInfo)
        {
            return false;
        }

        try
        {
            using var helper = Process.Start(startInfo);
            if (helper is null)
            {
                return false;
            }

            using var timeout = new CancellationTokenSource(HelperTimeout, TimeProvider.System);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
            try
            {
                await helper.WaitForExitAsync(linked.Token);
                return helper.ExitCode == 0;
            }
            catch (OperationCanceledException)
            {
                helper.Kill(entireProcessTree: true);
                cancellationToken.ThrowIfCancellationRequested();
                return false;
            }
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }

    public async Task<bool> StopAsync(int processId, TimeSpan grace, CancellationToken cancellationToken)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            if (grace > TimeSpan.Zero && await InterruptAsync(processId, cancellationToken))
            {
                using var timeout = new CancellationTokenSource(grace, TimeProvider.System);
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
                try
                {
                    await process.WaitForExitAsync(linked.Token);
                    return true;
                }
                catch (OperationCanceledException) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
                {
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
}
