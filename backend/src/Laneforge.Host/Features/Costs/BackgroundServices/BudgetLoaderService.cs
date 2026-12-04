using Laneforge.Host.Features.Costs.Services;

namespace Laneforge.Host.Features.Costs.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed class BudgetLoaderService(BudgetSettingsService budgets) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => budgets.LoadAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
