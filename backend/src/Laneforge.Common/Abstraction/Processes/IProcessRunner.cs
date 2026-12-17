using Laneforge.Common.Processes;

namespace Laneforge.Common.Abstraction.Processes;

public interface IProcessRunner
{
    Task<ProcessResult> RunAsync(ProcessRequest request, CancellationToken cancellationToken);
    IRunningProcess Start(ProcessRequest request);
}
