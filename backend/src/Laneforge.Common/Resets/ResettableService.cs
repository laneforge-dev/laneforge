using Laneforge.Common.Abstraction.Testing;

namespace Laneforge.Common.Resets;

internal sealed class ResettableService(object service) : IResettableState
{
    public ValueTask ResetAsync(CancellationToken cancellationToken) =>
        service is IResettableState state ? state.ResetAsync(cancellationToken) : ValueTask.CompletedTask;
}
