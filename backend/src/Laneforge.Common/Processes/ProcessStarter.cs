using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Laneforge.Common.Abstraction.Environment;
using Laneforge.Common.Abstraction.Processes;
using Laneforge.Common.Metrics;
using Laneforge.Common.Processes.Windows;

namespace Laneforge.Common.Processes;

[SingletonService]
internal sealed class ProcessStarter(IProcessControl control, IUserEnvironment environment, IOwnedProcesses owned)
{
    private readonly Lazy<WindowsJobObject?> _job = new(WindowsJobObject.TryCreate);

    public RunningProcess Start(ProcessRequest request, ProcessOptions options, Laneforge.Common.Abstraction.Memory.IBufferPool pool)
    {
        Validate(request);
        var startInfo = CreateStartInfo(request);
        try
        {
            var process = Process.Start(startInfo) ?? throw new Win32Exception("The process did not start.");
            if (OperatingSystem.IsWindows() && request.Launch is not ProcessLaunch.Detached)
            {
                _job.Value?.TryAssign(process);
            }

            if (request.EndsWithHost)
            {
                owned.Track(process.Id);
            }

            CommonMetrics.ProcessesStarted.Add(1, new KeyValuePair<string, object?>("executable", Path.GetFileNameWithoutExtension(request.Executable)));
            return new RunningProcess(process, request, options, pool, control);
        }
        catch (Win32Exception exception)
        {
            throw new ProcessStartException(request.Executable, exception);
        }
    }

    private ProcessStartInfo CreateStartInfo(ProcessRequest request)
    {
        var redirect = request.Launch is ProcessLaunch.Attached;
        var executable = request.Executable;
        string? commandLine = null;
        if (OperatingSystem.IsWindows() && WindowsCommandLine.RequiresCommandShell(executable))
        {
            var commandShell = environment.Variable("ComSpec") is { Length: > 0 } value ? value : "cmd.exe";
            commandLine = WindowsCommandLine.BuildCommandShellArguments(executable, request.Arguments);
            executable = commandShell;
        }

        var startInfo = new ProcessStartInfo(executable)
        {
            WorkingDirectory = request.WorkingDirectory ?? string.Empty,
            UseShellExecute = false,
            RedirectStandardInput = redirect,
            RedirectStandardOutput = redirect,
            RedirectStandardError = redirect,
            CreateNoWindow = request.Launch is ProcessLaunch.Detached
        };
        if (redirect)
        {
            var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            startInfo.StandardInputEncoding = encoding;
            startInfo.StandardOutputEncoding = encoding;
            startInfo.StandardErrorEncoding = encoding;
        }

        if (OperatingSystem.IsWindows() && request.Launch is ProcessLaunch.Detached)
        {
            startInfo.CreateNewProcessGroup = true;
        }

        if (commandLine is not null)
        {
            startInfo.Arguments = commandLine;
        }
        else
        {
            foreach (var argument in request.Arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }
        }

        foreach (var prefix in request.RemoveEnvironmentPrefixes)
        {
            foreach (var name in startInfo.Environment.Keys.Where(name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToArray())
            {
                startInfo.Environment.Remove(name);
            }
        }

        foreach (var (name, value) in request.Environment)
        {
            if (value is null)
            {
                startInfo.Environment.Remove(name);
            }
            else
            {
                startInfo.Environment[name] = value;
            }
        }

        return startInfo;
    }

    private static void Validate(ProcessRequest request)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Executable);
        if (request.Launch is not ProcessLaunch.Attached && !request.Input.IsEmpty)
        {
            throw new ArgumentException("Detached and inherited-console processes cannot receive redirected input.", nameof(request));
        }
    }
}
