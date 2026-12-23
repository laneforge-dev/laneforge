namespace Laneforge.Common.Abstraction.Testing;

public interface IResettableState
{
    ValueTask ResetAsync(CancellationToken cancellationToken);
}
