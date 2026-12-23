namespace Laneforge.Common.Abstraction.Processes;

public interface IOwnedProcesses
{
    Task OpenAsync();
    void Track(int processId);
    Task CloseAsync();
}
