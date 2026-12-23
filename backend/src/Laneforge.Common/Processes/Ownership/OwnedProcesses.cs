using System.ComponentModel;
using System.Diagnostics;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Common.Abstraction.Processes;
using Microsoft.Extensions.Logging;

namespace Laneforge.Common.Processes.Ownership;

[SingletonService(typeof(IOwnedProcesses))]
internal sealed partial class OwnedProcesses(ILaneforgeDirectories directories, SelfCommand self, ILogger<OwnedProcesses> logger) : IOwnedProcesses
{
    private readonly Lock _gate = new();
    private ProcessLedger? _ledger;
    private Process? _guard;

    public async Task OpenAsync()
    {
        Directory.CreateDirectory(directories.Processes);
        foreach (var abandoned in ProcessLedger.Abandoned(directories.Processes))
        {
            LogAbandoned(abandoned.FilePath);
            await abandoned.EndAsync(TimeSpan.Zero);
        }

        if (ProcessIdentity.Of(System.Environment.ProcessId) is not { } host)
        {
            return;
        }

        var ledger = ProcessLedger.For(directories.Processes, host);
        if (!OperatingSystem.IsWindows())
        {
            _guard = StartGuard(ledger);
        }

        _ledger = ledger;
    }

    public void Track(int processId)
    {
        if (_ledger is not { } ledger || ProcessIdentity.Of(processId) is not { } process)
        {
            return;
        }

        try
        {
            lock (_gate)
            {
                ledger.Add(process);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogTrackFailed(processId, exception);
        }
    }

    public async Task CloseAsync()
    {
        if (_ledger is { } ledger)
        {
            await ledger.EndAsync(TimeSpan.Zero);
        }

        _guard?.StandardInput.Close();
        _guard?.Dispose();
        _guard = null;
    }

    private Process? StartGuard(ProcessLedger ledger)
    {
        if (self.Create(null, [ProcessGuard.Command, ledger.FilePath]) is not { } startInfo)
        {
            return null;
        }

        startInfo.RedirectStandardInput = true;
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;
        try
        {
            return Process.Start(startInfo);
        }
        catch (Win32Exception exception)
        {
            LogGuardFailed(exception);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Ending the agent processes of an earlier run listed in {File}")]
    private partial void LogAbandoned(string file);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Process {ProcessId} could not be recorded and may outlive a crash of the host")]
    private partial void LogTrackFailed(int processId, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The process guard did not start, agents may outlive a crash of the host")]
    private partial void LogGuardFailed(Exception exception);
}
