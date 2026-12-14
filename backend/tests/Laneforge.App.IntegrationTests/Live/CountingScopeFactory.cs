using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Live;

internal sealed class CountingScopeFactory(IServiceScopeFactory inner) : IServiceScopeFactory
{
    private int _created;

    public int Created => _created;

    public IServiceScope CreateScope()
    {
        Interlocked.Increment(ref _created);
        return inner.CreateScope();
    }
}
