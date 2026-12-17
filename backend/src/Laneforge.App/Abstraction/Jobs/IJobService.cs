namespace Laneforge.App.Abstraction.Jobs;

internal interface IJobService
{
    Task RunAsync(CancellationToken cancellationToken);
}
