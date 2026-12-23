namespace Laneforge.App.Abstraction.Testing;

public interface IAppStateReset
{
    Task ResetAsync(CancellationToken cancellationToken);
}
