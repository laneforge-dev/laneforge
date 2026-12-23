using Laneforge.App.Abstraction.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Fakes;

internal sealed class CountingUnitOfWorkFactory(IUnitOfWorkFactory inner) : IUnitOfWorkFactory
{
    private int _commits;

    public int Commits => Volatile.Read(ref _commits);

    public IUnitOfWork Begin() => new CountingUnitOfWork(inner.Begin(), this);

    public void RecordCommit() => Interlocked.Increment(ref _commits);

    public static void Decorate(IServiceCollection services)
    {
        var descriptor = services.Last(service => service.ServiceType == typeof(IUnitOfWorkFactory));
        services.Remove(descriptor);
        services.AddScoped<IUnitOfWorkFactory>(provider => new CountingUnitOfWorkFactory(
            (IUnitOfWorkFactory)ActivatorUtilities.CreateInstance(provider, descriptor.ImplementationType!)));
    }
}
