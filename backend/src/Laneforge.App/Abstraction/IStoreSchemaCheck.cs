namespace Laneforge.App.Abstraction;

public interface IStoreSchemaCheck
{
    Task EnsureCurrentAsync(CancellationToken cancellationToken);
}
