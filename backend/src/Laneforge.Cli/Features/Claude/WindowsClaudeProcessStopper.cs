using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.Versioning;
using Laneforge.Cli.Abstraction.Claude;

namespace Laneforge.Cli.Features.Claude;

[SingletonService(typeof(IClaudeProcessStopper))]
[SupportedOSPlatform("windows")]
internal sealed class WindowsClaudeProcessStopper : IClaudeProcessStopper
{
    private static readonly TimeSpan GracePeriod = TimeSpan.FromSeconds(5);

    private readonly WindowsConsole.Modes _modes;

    public WindowsClaudeProcessStopper()
    {
        WindowsConsole.EnableInterrupts();
        _modes = WindowsConsole.CaptureModes();
    }

    public async Task<bool> StopAsync(Process process)
    {
        if (await InterruptAsync(process.Id) && await ExitsWithinGracePeriodAsync(process))
        {
            return true;
        }

        try
        {
            process.Kill(true);
            await process.WaitForExitAsync();
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
        {
            return false;
        }

        WindowsConsole.Restore(_modes);
        return true;
    }

    private static async Task<bool> InterruptAsync(int pid)
    {
        var startInfo = new ProcessStartInfo(Environment.ProcessPath!)
        {
            UseShellExecute = false,
            CreateNoWindow = true
        };
        if (string.Equals(Path.GetFileNameWithoutExtension(startInfo.FileName), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            startInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "laneforge-cli.dll"));
        }

        startInfo.ArgumentList.Add(WindowsConsole.InterruptCommand);
        startInfo.ArgumentList.Add(pid.ToString(CultureInfo.InvariantCulture));
        try
        {
            using var helper = Process.Start(startInfo);
            if (helper is null)
            {
                return false;
            }

            using var timeout = new CancellationTokenSource(GracePeriod);
            await helper.WaitForExitAsync(timeout.Token);
            return helper.ExitCode == 0;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or OperationCanceledException)
        {
            return false;
        }
    }

    private static async Task<bool> ExitsWithinGracePeriodAsync(Process process)
    {
        using var timeout = new CancellationTokenSource(GracePeriod);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
