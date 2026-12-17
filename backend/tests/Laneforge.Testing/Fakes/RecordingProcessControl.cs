using Laneforge.Common.Abstraction.Processes;

namespace Laneforge.Testing.Fakes;

public sealed class RecordingProcessControl : IProcessControl
{
    private readonly List<int> _interrupted = [];
    private readonly List<int> _stopped = [];

    public IReadOnlyList<int> Interrupted => _interrupted;
    public IReadOnlyList<int> Stopped => _stopped;

    public Task<bool> InterruptAsync(int processId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _interrupted.Add(processId);
        return Task.FromResult(true);
    }

    public Task<bool> StopAsync(int processId, TimeSpan grace, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _stopped.Add(processId);
        return Task.FromResult(true);
    }
}
