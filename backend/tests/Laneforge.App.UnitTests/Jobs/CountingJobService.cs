using Laneforge.App.Abstraction.Jobs;

namespace Laneforge.App.UnitTests.Jobs;

internal sealed class CountingJobService(JobRunLog log) : IJobService
{
    public Task RunAsync(CancellationToken cancellationToken) => log.RunAsync(this);
}
