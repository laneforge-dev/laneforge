namespace Laneforge.Common.Abstraction.Processes;

public interface IProcessControl
{
    Task<bool> InterruptAsync(int processId, CancellationToken cancellationToken);
    Task<bool> StopAsync(int processId, TimeSpan grace, CancellationToken cancellationToken);
}
