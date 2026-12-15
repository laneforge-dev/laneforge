using Laneforge.App.Abstraction.Startup;

namespace Laneforge.App.Workspaces.Radar;

internal sealed class RadarStateLoader(IServiceScopeFactory scopes) : IAppStateLoader
{
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<RadarRefresher>().RunAsync(cancellationToken);
    }
}
