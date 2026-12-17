using System.Runtime.InteropServices;

namespace Laneforge.Agents.Claude.Launcher;

internal sealed class ClaudeLaunch(Guid launchId, string executable, string plugin, AgentSettings settings)
{
    private static readonly TimeSpan StopGrace = TimeSpan.FromSeconds(5);
    private readonly Lock _gate = new();
    private IRunningProcess? _child;
    private volatile bool _terminating;
    private volatile bool _stopping;

    public Guid LaunchId => launchId;

    public string Executable => executable;

    public string Plugin => plugin;

    public AgentSettings Settings => settings;

    public bool Terminating => _terminating;

    public bool Stopping
    {
        get => _stopping;
        set => _stopping = value;
    }

    public IRunningProcess? Child
    {
        get
        {
            lock (_gate)
            {
                return _child;
            }
        }
        set
        {
            lock (_gate)
            {
                _child = value;
            }
        }
    }

    public IDisposable RegisterSignals(IProcessControl processControl)
    {
        var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, context =>
        {
            lock (_gate)
            {
                context.Cancel = _child is not null || _stopping;
            }
        });
        var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
        {
            lock (_gate)
            {
                _terminating = true;
                if (_child is { } child)
                {
                    context.Cancel = true;
                    _ = StopAsync(processControl, child.Id);
                }
            }
        });
        return new ClaudeSignalRegistrations(interrupt, terminate);
    }

    public static async Task<bool> StopAsync(IProcessControl processControl, int processId)
    {
        var interrupted = await processControl.InterruptAsync(processId, CancellationToken.None);
        return await processControl.StopAsync(processId, StopGrace, CancellationToken.None) || interrupted;
    }
}
