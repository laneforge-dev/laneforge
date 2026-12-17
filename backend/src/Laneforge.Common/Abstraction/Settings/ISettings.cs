namespace Laneforge.Common.Abstraction.Settings;

public interface ISettings<T> where T : class
{
    T Current { get; }
    Task SaveAsync(T value, CancellationToken cancellationToken);
    event Action<T>? Changed;
}
