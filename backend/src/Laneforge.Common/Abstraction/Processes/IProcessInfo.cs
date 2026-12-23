namespace Laneforge.Common.Abstraction.Processes;

public interface IProcessInfo
{
    bool HasExited(int processId);
}
