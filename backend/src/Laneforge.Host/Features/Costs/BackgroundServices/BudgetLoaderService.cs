using Laneforge.Host.Features.Costs.Services;

namespace Laneforge.Host.Features.Costs.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed class BudgetLoaderService(IServiceScopeFactory scopeFactory) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<BudgetSettingsService>().LoadAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
