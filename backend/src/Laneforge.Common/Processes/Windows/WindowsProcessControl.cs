using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.Versioning;
using Laneforge.Common.Abstraction.Processes;
using Microsoft.Extensions.Options;

namespace Laneforge.Common.Processes.Windows;

[SingletonService(typeof(IProcessControl))]
[SupportedOSPlatform("windows")]
internal sealed class WindowsProcessControl(IOptions<ProcessOptions> options) : IProcessControl
{
    public async Task<bool> InterruptAsync(int processId, CancellationToken cancellationToken)
    {
        var executable = options.Value.InterruptHelperPath ?? System.Environment.ProcessPath;
        if (executable is null)
        {
            return false;
        }

        var startInfo = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true
        };
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            startInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "laneforge-cli.dll"));
        }

        startInfo.ArgumentList.Add(ProcessInterruptHelper.Command);
        startInfo.ArgumentList.Add(processId.ToString(CultureInfo.InvariantCulture));
        try
        {
            using var helper = Process.Start(startInfo);
            if (helper is null)
            {
                return false;
            }

            await helper.WaitForExitAsync(cancellationToken);
            return helper.ExitCode == 0;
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
            if (await InterruptAsync(processId, cancellationToken))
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
