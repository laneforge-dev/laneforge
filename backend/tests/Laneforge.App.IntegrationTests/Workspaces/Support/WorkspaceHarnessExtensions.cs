using Laneforge.App.Workspaces.Lanes.Deletions;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Workspaces.Support;

internal static class WorkspaceHarnessExtensions
{
    public static async Task RefreshRadarAsync(this AppHarness harness, Guid repositoryId)
    {
        await using var scope = harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<RadarRefresher>().RefreshAsync(repositoryId, TestContext.Current.CancellationToken);
    }

    public static async Task ProcessDeletionsAsync(this AppHarness harness)
    {
        await using var scope = harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<LaneDeletionProcessor>().RunAsync(TestContext.Current.CancellationToken);
    }
}
