using Laneforge.Common.Abstraction.Settings;

namespace Laneforge.Testing.Fakes;

public sealed class InMemorySettings<T>(T initial) : ISettings<T> where T : class
{
    public T Current { get; private set; } = initial;
    public event Action<T>? Changed;

    public Task SaveAsync(T value, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Current = value;
        Changed?.Invoke(value);
        return Task.CompletedTask;
    }
}
