namespace Laneforge.App.Abstraction;

public interface IAppStartup
{
    Task StartAsync(CancellationToken cancellationToken);
}
