using Laneforge.Common.Abstraction.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Testing.Fakes;

public sealed class CountingSettings<T>(ISettings<T> inner) : ISettings<T> where T : class
{
    private int _saves;

    public int Saves => Volatile.Read(ref _saves);

    public T Current => inner.Current;

    public event Action<T>? Changed
    {
        add => inner.Changed += value;
        remove => inner.Changed -= value;
    }

    public async Task SaveAsync(T value, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _saves);
        await inner.SaveAsync(value, cancellationToken);
    }

    public static void Decorate(IServiceCollection services)
    {
        var descriptor = services.Last(service => service.ServiceType == typeof(ISettings<T>));
        services.Remove(descriptor);
        services.AddSingleton<ISettings<T>>(provider => new CountingSettings<T>(Create(provider, descriptor)));
    }

    private static ISettings<T> Create(IServiceProvider provider, ServiceDescriptor descriptor) =>
        descriptor switch
        {
            { ImplementationInstance: ISettings<T> instance } => instance,
            { ImplementationFactory: { } factory } => (ISettings<T>)factory(provider),
            { ImplementationType: { } type } => (ISettings<T>)ActivatorUtilities.CreateInstance(provider, type),
            _ => throw new InvalidOperationException($"No settings registration for {typeof(T).Name}.")
        };
}
